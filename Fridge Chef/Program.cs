using System.Security.Claims;
using System.Threading.RateLimiting;
using Fridge_Chef.Data;
using Fridge_Chef.Middleware;
using Fridge_Chef.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Local secrets live next to README (git-ignored), not in %APPDATA%\UserSecrets.
builder.Configuration.AddJsonFile(Path.Combine(builder.Environment.ContentRootPath, "..", "secrets.json"), optional: true);

// Kerberos (GSS) encryption is off: Supabase doesn't use it, and slim Docker images don't ship its library.
var connectionString = new NpgsqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."))
    { GssEncryptionMode = GssEncryptionMode.Disable }.ConnectionString;
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// With SMTP set up, new accounts must confirm their email (Identity only sends password resets to
// confirmed addresses). Without it the site still works, just without confirmation or password reset.
var emailEnabled = SmtpEmailService.IsConfigured(builder.Configuration);
if (emailEnabled) builder.Services.AddTransient<IEmailSender, SmtpEmailService>();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = emailEnabled;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddSignInManager<LockoutSignInManager>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "__Host-fridge.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "__Host-fridge.af";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
});

// Every page needs a logged-in user unless it says [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Limits form posts (login, register) per IP to slow down brute force and spam.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.CreateChained(
        PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            HttpMethods.IsGet(ctx.Request.Method)
                ? RateLimitPartition.GetNoLimiter("get")
                : RateLimitPartition.GetFixedWindowLimiter(
                    ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) })),
        // Forms that send an email get a much tighter limit, so the site can't be used to flood someone's inbox.
        PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            RateLimits.SendsEmail(ctx.Request)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    "mail:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(15) })
                : RateLimitPartition.GetNoLimiter("other")));

    // Every recipe is an AI call with a small free quota, so each account gets a few per 10 minutes.
    o.AddPolicy(RateLimits.Ai, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10) }));
});

builder.Services.AddScoped<IRecipeService, GeminiRecipeService>();
builder.Services.AddSingleton<ICookingService, CookingService>();
builder.Services.AddHealthChecks();

// Browsers remember for a year to open the site over HTTPS only.
builder.Services.AddHsts(o =>
{
    o.MaxAge = TimeSpan.FromDays(365);
    o.IncludeSubDomains = true;
});

// Cookie encryption keys live in the database, so restarts and redeploys don't log people out.
builder.Services.AddDataProtection().PersistKeysToDbContext<ApplicationDbContext>().SetApplicationName("FridgeChef");

// Hosts like Render put a proxy in front of the app. Only when "Proxy:Trusted" is true do we
// believe its X-Forwarded-* headers; otherwise anyone could fake their IP and dodge the rate limits.
var behindProxy = builder.Configuration.GetValue<bool>("Proxy:Trusted");
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (behindProxy) app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

// Behind a hosting proxy, HTTPS is enforced by the proxy itself.
if (!behindProxy) app.UseHttpsRedirection();
app.UseRequestLocalization("en-US");
app.UseRouting();
app.UseAuthentication();
// After authentication, so the AI limit counts per account and not per shared IP address.
app.UseRateLimiter();
app.UseAuthorization();

// The layout links CSS as file.css?v=<content hash>, so a changed file gets a new URL and browsers
// may keep each one for a year instead of asking again on every page.
app.Use((ctx, next) =>
{
    if (ctx.Request.Query.ContainsKey("v") && ctx.Request.Path.Value?.EndsWith(".css", StringComparison.OrdinalIgnoreCase) == true)
        ctx.Response.OnStarting(() =>
        {
            if (ctx.Response.StatusCode == StatusCodes.Status200OK)
                ctx.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Task.CompletedTask;
        });
    return next();
});

app.MapStaticAssets().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();

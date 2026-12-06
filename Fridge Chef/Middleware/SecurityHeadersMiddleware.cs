namespace Fridge_Chef.Middleware
{
    // Adds browser security headers to every response.
    public class SecurityHeadersMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            var h = context.Response.Headers;
            // The site uses no JavaScript, so scripts are blocked entirely.
            h.ContentSecurityPolicy = "default-src 'self'; script-src 'none'; style-src 'self'; " +
                                      "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
            h.XContentTypeOptions = "nosniff";
            h.XFrameOptions = "DENY";
            h["Referrer-Policy"] = "no-referrer";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            h["Cross-Origin-Opener-Policy"] = "same-origin";
            // Other sites can't embed our pages or files.
            h["Cross-Origin-Resource-Policy"] = "same-origin";
            // Pages show private recipes: don't let the browser or a shared proxy keep them (Back after logout).
            // Static files set their own Cache-Control, which wins.
            context.Response.OnStarting(() =>
            {
                if (!h.ContainsKey("Cache-Control")) h.CacheControl = "no-store";
                return Task.CompletedTask;
            });
            await next(context);
        }
    }
}

namespace Fridge_Chef.Middleware
{
    // Adds browser security headers to every response.
    public class SecurityHeadersMiddleware(RequestDelegate next)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            var h = context.Response.Headers;
            // The site uses no JavaScript, so scripts are blocked entirely.
            h.ContentSecurityPolicy = "default-src 'self'; script-src 'none'; style-src 'self'; style-src-attr 'unsafe-inline'; " +
                                      "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
            h.XContentTypeOptions = "nosniff";
            h.XFrameOptions = "DENY";
            h["Referrer-Policy"] = "no-referrer";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
            h["Cross-Origin-Opener-Policy"] = "same-origin";
            // Other sites can't embed our pages or files.
            h["Cross-Origin-Resource-Policy"] = "same-origin";
            await next(context);
        }
    }
}

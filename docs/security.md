# Security

## Accounts

- Passwords: at least 8 characters, stored as ASP.NET Identity hashes.
- After 5 wrong passwords the account is locked for 15 minutes. Identity's own login page doesn't do this, so `LockoutSignInManager` forces it.
- Every failed login shows the same message, so the form can't be used to find out which emails are registered.
- Email confirmation and password reset by link (when SMTP is set up). The forgot-password form answers the same whether the email exists or not. Using a reset link also confirms the email and ends a lockout.
- Optional two-factor sign-in with an authenticator app. The QR code is drawn on the server, so it works without JavaScript.
- Sign-in lasts 8 hours (sliding). Password changes and "log out everywhere" take effect within 5 minutes.

## Requests

- Every page requires login unless marked otherwise. Every form has a CSRF token.
- Cookies use the `__Host-` prefix, `Secure`, `HttpOnly` (sign-in) and `SameSite`.
- Signed-in pages are sent with `Cache-Control: no-store` (the antiforgery token in the layout's logout form sets it), so recipes don't stay in a shared computer's browser cache.
- Rate limits (`Program.cs`, `RateLimits`):
  - 60 form posts a minute per IP;
  - 5 emails per 15 minutes per IP across register, forgot password and resend confirmation, so the site can't be used to flood someone's inbox;
  - 10 AI recipe requests per 10 minutes per account. `UseRateLimiter` runs after `UseAuthentication`, so this counts per account, not per shared IP.
- Headers: a strict Content Security Policy (`script-src 'none'`), `X-Frame-Options: DENY`, `nosniff`, `no-referrer`, `Cross-Origin-Opener-Policy` and `Cross-Origin-Resource-Policy: same-origin`, and HSTS for one year (`SecurityHeadersMiddleware`, `Program.cs`).
- `X-Forwarded-*` headers are only trusted when `Proxy:Trusted` is on, so nobody can fake their IP to dodge rate limits.

## Recipes and the AI

- Every recipe query filters by the current user. Someone else's recipe gives 404 for viewing, rating and saving.
- Search escapes `%` and `_`, so a search can't match everything.
- The fridge list goes to the AI inside `<fridge>` tags, and the system prompt tells the model to ignore instructions inside it. The AI's answer must match a JSON schema; broken recipes are dropped and fields are cut to the database limits (`RecipeResponseParser`).
- AI keys stay on the server and are never sent to the browser.
- Storage caps per account: History keeps the newest 100 unsaved recipes (older ones are deleted when new ones arrive), and My recipes holds up to 50.

## Data

- The database role that the site uses owns only its own tables, and Row Level Security is on for all of them. The `postgres` role can't read them.
- Cookie encryption keys are stored in the database, so restarts don't log people out.
- Emails are sent as plain text with link tracking off, so the one-time links can't be rewritten by the mail service.
- Deleting the account deletes its recipes too.

## Checking it

- `dotnet list "Fridge Chef/Fridge Chef.csproj" package --vulnerable --include-transitive`: no known vulnerable packages (December 2026).
- [Mozilla HTTP Observatory](https://developer.mozilla.org/en-US/observatory) on the deployed site.
- GitHub (repository Security tab): Dependabot alerts and security updates, CodeQL code scanning, secret scanning with push protection.
- Supabase → Advisors → Security Advisor. "RLS enabled, no policy" is expected: only the site's own role may use the tables.
- [OWASP ZAP](https://www.zaproxy.org/) passive scan of your own deployment: `docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t https://<your-site>`

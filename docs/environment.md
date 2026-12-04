# Environment

## Settings

| Setting | Required | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | yes | PostgreSQL connection string (Supabase Session pooler) |
| `Gemini:ApiKey` | for recipes | Google Gemini API key (free tier). When set, recipes come from Gemini |
| `Anthropic:ApiKey` | no | Claude API key, used only when `Gemini:ApiKey` is empty. Paid per use |
| `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password`, `Smtp:From` | no | SMTP server for account confirmation and password reset emails (e.g. Brevo). When `Smtp:Host` is set, new accounts must confirm their email |
| `Proxy:Trusted` | on hosting | `true` behind a hosting proxy: trusts its `X-Forwarded-*` headers for HTTPS and client IPs |

Without any AI key the site still runs; asking for a recipe just says the kitchen is closed.

## Locally: `secrets.json`

Secrets go into `secrets.json` **next to the main README** (not in `%APPDATA%\UserSecrets`). It is git-ignored. Example with fake values:

```json
{
  "ConnectionStrings:DefaultConnection": "Host=aws-0-eu-central-1.pooler.supabase.com;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<password>;SSL Mode=Require",
  "Gemini:ApiKey": "AIza..."
}
```

## The AI key

- **Gemini (free):** in [Google AI Studio](https://aistudio.google.com) choose **Get API key**, then **Create API key**. Without billing turned on, the project stays on the free tier: no charges, but daily limits apply, and Google may use the prompts to improve its products.
- **Claude (paid):** create a key in the [Claude Console](https://console.anthropic.com) under **API keys** and add credit. Set a monthly spend limit as a safety net.

## On the host

Use environment variables with `__` instead of `:`, for example `ConnectionStrings__DefaultConnection` and `Gemini__ApiKey`.

### Render

`render.yaml` describes the service (Docker, free plan, Frankfurt, health check on `/health`). In Render choose **New → Blueprint**, pick the repository and fill in the secret values it asks for: the connection string, the Gemini key and, for email, the Brevo SMTP login, key and sender address. The `Dockerfile` already sets `Proxy__Trusted=true`.

To try the image locally: `docker build -t fridge-chef .`, then `docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="..." fridge-chef`. Plain `http://localhost:8080` login pages fail on purpose: the cookies are `Secure`, so they need the HTTPS proxy.

### Email (Brevo)

In [Brevo](https://www.brevo.com) add and verify a sender address, then under **SMTP & API** create an SMTP key. Use `smtp-relay.brevo.com`, port `2525` (Render's free plan blocks 25, 465 and 587), the SMTP login as `Smtp:User`, the key as `Smtp:Password` and the verified address as `Smtp:From`.

## Never commit

`secrets.json` or any other file with a password or key.

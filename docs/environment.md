# Environment

## Settings

| Setting | Required | What it does |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | yes | PostgreSQL connection string (Supabase Session pooler) |
| `Gemini:ApiKey` | for recipes | Google Gemini API key (free tier). When set, recipes come from Gemini |
| `Anthropic:ApiKey` | no | Claude API key, used only when `Gemini:ApiKey` is empty. Paid per use |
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

## Never commit

`secrets.json` or any other file with a password or key.

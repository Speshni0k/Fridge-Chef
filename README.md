# Fridge Chef

**Cook with what you already have.** List what's left in your fridge, say how many people you're feeding and how much time you've got, and the AI chef turns it into recipes. It tells you what's missing, if anything, and keeps your recipes so you can find, rate and cook them again.

**Try it:** https://fridge-chef-su9l.onrender.com
<sub>Free hosting: the first visit after a quiet spell can take up to a minute while the server wakes up.</sub>

![Three different recipes made from the same fridge](docs/images/three-recipes.png)

## How it works

1. **Register** with your email and confirm it from the link the site sends you.
2. Open **Cook** and type what you have, for example "half a cauliflower, a tin of chickpeas, Greek yogurt, a lemon". Not sure what to write? Pick one of the examples. Salt, pepper, oil, sugar and flour are assumed.
3. Pick servings, the time you have and how many recipes you want (1 to 3), then press **Cook something**.

   ![The Cook page with examples, tips and recently cooked recipes](docs/images/cook.png)

4. You get recipes with amounts, short steps and a **"You'll also need"** list. Ask for two or three and they come side by side, each one a different kind of dish.
5. Don't like it? **Other recipe from this fridge** asks again with the same list. The chef knows your last 15 dishes, so it won't serve the same one twice.

   | On a computer | On a phone |
   | --- | --- |
   | ![A recipe with ingredients, steps, a 5-star rating and the "Other recipe" button](docs/images/recipe.png) | <img src="docs/images/mobile.png" alt="The same kind of recipe page on a phone" width="300"> |

6. Rate a recipe or press **Save to My recipes** to keep it. **My recipes** holds your favourites (up to 50). **History** keeps your last 100 recipes, and saved ones are marked with a star. Search both by title or ingredient and filter by rating.

   ![History: every recipe the chef made, with stars for saved ones](docs/images/history.png)

## What makes it special

- **No JavaScript at all.** Every page is plain server-rendered HTML, so it's light, fast and works on any phone. Even the 2FA QR code is drawn on the server.
- **Your recipes are yours.** Every page and action checks that the recipe belongs to you; someone else's recipe is simply "not found".
- **Secure accounts.** Email confirmation, password reset, lockout after 5 wrong passwords, optional two-factor sign-in with an authenticator app, a strict Content Security Policy and rate limits. Details in [docs/security.md](docs/security.md).
- **Built for privacy.** No ads, trackers or analytics. Only your food list is sent to the AI.
- **Careful with the AI quota.** Each account gets 10 recipes per 10 minutes and the AI key never leaves the server. When the main Gemini model is busy, a lighter one answers instead.
- **Tidy database.** Old unsaved recipes drop out of History on their own, and every table is locked down with Row Level Security.

## Built with

| | |
| --- | --- |
| Web | ASP.NET Core MVC and Razor Pages on .NET 10, Bootstrap 5 (CSS only) |
| Data | Entity Framework Core, PostgreSQL on Supabase |
| Accounts | ASP.NET Identity, email through Brevo SMTP, QRCoder for 2FA |
| AI | Google Gemini through the official Google Gen AI .NET SDK, answers checked against a JSON schema |
| Hosting | Docker on Render |
| Tests | xUnit |

## Run it yourself

1. Create `secrets.json` next to this README (it is git-ignored):

   ```json
   {
     "ConnectionStrings:DefaultConnection": "Host=<pooler-host>;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<password>;SSL Mode=Require",
     "Gemini:ApiKey": "<free key from Google AI Studio>"
   }
   ```

   Email is optional: add `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password` and `Smtp:From` to turn on email confirmation and password reset (see [settings and secrets](docs/environment.md)).
2. Create the tables: `dotnet ef database update --project "Fridge Chef"`
3. Run: `dotnet run --project "Fridge Chef" --launch-profile https` (or the `https` profile in Visual Studio), then open https://localhost:7205.

Without an API key the site still runs; asking for a recipe just says the kitchen is closed.

Tests: `dotnet test`

## Deploy

`render.yaml` and the `Dockerfile` describe the whole service. In Render choose **New → Blueprint**, pick this repository and fill in the secrets it asks for. Every push to `master` deploys again. Step by step in [settings and secrets](docs/environment.md#render).

## Documentation

More in [`docs`](docs/README.md): [architecture](docs/architecture.md), [settings and secrets](docs/environment.md), [database](docs/database-setup.md) and [security](docs/security.md).

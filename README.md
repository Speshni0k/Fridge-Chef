# Fridge Chef

**Cook with what you already have.** List what's left in your fridge, say how many people you're feeding and how much time you've got, and the AI chef turns it into a recipe. It tells you what's missing, if anything, and keeps every recipe so you can search and rate them later.

## How it works

1. Register and open **Cook**.
2. Type your foods, for example "half a cauliflower, a tin of chickpeas, Greek yogurt, a lemon". Salt, pepper, oil, sugar and flour are assumed.
3. Pick servings and the time you have, then press **Cook something**.
4. You get a recipe with amounts, short steps and a "You'll also need" list.
5. **History** keeps your last 100 recipes. Save the ones you like (or just rate them) to **My recipes**, which holds up to 50 and keeps them for good. Search both by title or ingredient and filter by stars.

## What makes it special

- **No JavaScript at all.** Every page is plain server-rendered HTML, so it's light and works on any phone.
- **Your recipes are yours.** Every page and action checks that the recipe belongs to you.
- **Built for privacy.** No ads, trackers or analytics. Only your food list is sent to the AI.
- **Careful with the AI quota.** Each account gets 10 recipes per 10 minutes, and the AI key never leaves the server.

## Built with

ASP.NET Core MVC on .NET 10, Entity Framework Core, PostgreSQL on Supabase, ASP.NET Identity, and Google Gemini through the official Google Gen AI .NET SDK.

## Run it yourself

1. Create `secrets.json` next to this README (it is git-ignored):

   ```json
   {
     "ConnectionStrings:DefaultConnection": "Host=<pooler-host>;Port=5432;Database=postgres;Username=<role>.<project-ref>;Password=<password>;SSL Mode=Require",
     "Gemini:ApiKey": "<free key from Google AI Studio>"
   }
   ```

2. Create the tables: `dotnet ef database update --project "Fridge Chef"`
3. Run: `dotnet run --project "Fridge Chef" --launch-profile https` (or the `https` profile in Visual Studio), then open https://localhost:7205.

Without an API key the site still runs; asking for a recipe just says the kitchen is closed.

Tests: `dotnet test`

## Documentation

More in [`docs`](docs/README.md): [architecture](docs/architecture.md), [settings and secrets](docs/environment.md) and [database](docs/database-setup.md).

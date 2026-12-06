# Architecture

One ASP.NET Core MVC project (`Fridge Chef`) and one test project (`Fridge Chef.Tests`). The same layout as Escape Room: one class per file.

| Folder | What's in it |
|---|---|
| `Controllers` | `HomeController` (landing, privacy, errors) and `RecipesController` (cook, My recipes, history, search, rate, save to favourites) |
| `Models` | `Recipe`, the only table besides Identity's |
| `DTOs/Recipes` | `GenerateRecipeDto` (the fridge form) and `GeneratedRecipeDto` (the AI's answer) |
| `ViewModels` | What list and error pages show |
| `Services` | `IRecipeService` with `GeminiRecipeService`, plus `RecipePrompt`, `RecipeResponseParser` and `SmtpEmailService` (confirmation and password reset emails, only when `Smtp:Host` is set) |
| `Security` | Rate-limit names and the sign-in manager that enforces lockout |
| `Middleware` | Security headers (CSP blocks all scripts) |
| `Data` | `ApplicationDbContext` and EF Core migrations |

## Making a recipe

1. `RecipesController.New` validates the form and is rate-limited per account (`RateLimits.Ai`: 10 per 10 minutes). It hands the work to `CookingService` (a singleton) and redirects to `Recipes/Cooking/{job id}` at once. That page shows an animated pan and the seconds so far, and reloads itself every 3 seconds through the `Refresh` header (no JavaScript). When the job is done it redirects to the recipe; on an error it shows the Cook form again with the message and the user's list. Jobs live in memory for 15 minutes and are tied to their owner, so a restart loses the ones in flight.
2. The AI gets the food list with a JSON schema, so the answer always has the same shape. Prompt and schema live in `RecipePrompt`. `GeminiRecipeService` asks `gemini-3.8-flash` (free tier). The free tier is often overloaded (503 "high demand"), so when that model is busy, or has not answered in 30 seconds (`MainModelTimeout`), it tries `gemini-3.1-flash-lite` (usually 2-6 seconds), and only then tells the user the chef is busy. Thinking stays at `Low`: `gemini-3.8-flash` rejects `Minimal`.

   The list goes inside `<fridge>` tags, and the system prompt tells the model to treat it only as food names. The titles of the user's last 15 recipes go inside `<avoid>` tags, so the chef suggests something new; the "Other recipe from this fridge" button (`_CookAgain`) posts the same list, servings, time limit and count again. To change the model, edit the model names in `GeminiRecipeService`.
3. `RecipeResponseParser` checks the JSON and cuts every field to the database limits. Any failure becomes a `RecipeGenerationException` whose message is safe to show.
4. The form asks for 1 to 3 recipes; one AI call returns them all, and the prompt asks for clearly different dishes. `CookingService` saves each recipe with the user as owner. Then the oldest unsaved recipes beyond the newest 100 are deleted (`HistoryLimit`); saved ones (My recipes, at most 50) stay. One recipe opens on its own page; several open together on `Recipes/Made?ids=...`, which only ever shows the user's own recipes.

## Ownership

Every query in `RecipesController` starts from `MyRecipes`, which filters by the logged-in user's id. Someone else's recipe id returns 404 for viewing, rating and saving alike.

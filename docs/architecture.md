# Architecture

One ASP.NET Core MVC project (`Fridge Chef`) and one test project (`Fridge Chef.Tests`). The same layout as Escape Room: one class per file.

| Folder | What's in it |
|---|---|
| `Controllers` | `HomeController` (landing, privacy, errors) and `RecipesController` (cook, list, search, rate, delete) |
| `Models` | `Recipe`, the only table besides Identity's |
| `DTOs/Recipes` | `GenerateRecipeDto` (the fridge form) and `GeneratedRecipeDto` (the AI's answer) |
| `ViewModels` | What list and error pages show |
| `Services` | `IRecipeService` with `GeminiRecipeService` and `ClaudeRecipeService`, plus `RecipePrompt`, `RecipeResponseParser` and `SmtpEmailService` (confirmation and password reset emails, only when `Smtp:Host` is set) |
| `Security` | Rate-limit names and the sign-in manager that enforces lockout |
| `Middleware` | Security headers (CSP blocks all scripts) |
| `Data` | `ApplicationDbContext` and EF Core migrations |

## Making a recipe

1. `RecipesController.New` validates the form and is rate-limited per account (`RateLimits.Ai`: 10 per 10 minutes).
2. The AI gets the food list with a JSON schema, so the answer always has the same shape. Prompt and schema live in `RecipePrompt` and are shared by both providers:
   - `GeminiRecipeService` (`gemini-3.8-flash`, free tier) is used when `Gemini:ApiKey` is set. The free tier is often overloaded (503 "high demand"), so when that model is busy it tries `gemini-3.1-flash-lite`, and only then tells the user the chef is busy;
   - `ClaudeRecipeService` (`claude-haiku-5-5`) is used otherwise.

   The list goes inside `<fridge>` tags, and the system prompt tells the model to treat it only as food names. To change the model, edit the `Model` constant of the generator.
3. `RecipeResponseParser` checks the JSON and cuts every field to the database limits. Any failure becomes a `RecipeGenerationException` whose message is safe to show.
4. The form asks for 1 to 3 recipes; one AI call returns them all, and the prompt asks for clearly different dishes. Each recipe is saved with the user as owner. One recipe opens on its own page; several open together on `Recipes/Made?ids=...`, which only ever shows the user's own recipes.

## Ownership

Every query in `RecipesController` starts from `MyRecipes`, which filters by the logged-in user's id. Someone else's recipe id returns 404 for viewing, rating and deleting alike.

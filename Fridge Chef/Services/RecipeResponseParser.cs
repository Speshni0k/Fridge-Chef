using System.Text.Json;

namespace Fridge_Chef.Services
{
    // Turns the AI's JSON into recipes and cuts every field to what the database and pages expect.
    // The schema already shapes the answer, but the text still comes from outside, so it is checked here.
    public static class RecipeResponseParser
    {
        public const int MaxListItems = 30;
        public const int MaxItemLength = 300;

        private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

        // Keeps up to maxCount usable recipes and drops broken ones; fails only when none is usable.
        public static List<GeneratedRecipeDto> Parse(string json, int maxCount)
        {
            GeneratedRecipeListDto? answer;
            try
            {
                answer = JsonSerializer.Deserialize<GeneratedRecipeListDto>(json, Options);
            }
            catch (JsonException ex)
            {
                throw new RecipeGenerationException("The chef's answer came back garbled. Try again.", ex);
            }

            var recipes = (answer?.Recipes ?? [])
                .Where(r => r != null && !string.IsNullOrWhiteSpace(r.Title) && r.Steps?.Count > 0)
                .Take(Math.Max(1, maxCount))
                .Select(Clean)
                .ToList();

            if (recipes.Count == 0)
                throw new RecipeGenerationException("The chef couldn't make a recipe from that. Try listing a few more foods.");

            return recipes;
        }

        private static GeneratedRecipeDto Clean(GeneratedRecipeDto r) => new()
        {
            Title = Cut(r.Title, 120),
            Summary = Cut(r.Summary, 500),
            Minutes = Math.Clamp(r.Minutes, 1, 600),
            Ingredients = CleanList(r.Ingredients),
            MissingIngredients = CleanList(r.MissingIngredients),
            Steps = CleanList(r.Steps),
        };

        private static string Cut(string? text, int max)
        {
            var t = (text ?? "").Trim();
            return t.Length <= max ? t : t[..max].TrimEnd();
        }

        private static List<string> CleanList(List<string>? items) =>
            (items ?? []).Select(i => Cut(i, MaxItemLength)).Where(i => i.Length > 0).Take(MaxListItems).ToList();
    }
}

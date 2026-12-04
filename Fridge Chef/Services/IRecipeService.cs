namespace Fridge_Chef.Services
{
    public interface IRecipeService
    {
        // Returns 1 to request.Count recipes, avoiding the dishes in "avoid" (titles the user got recently).
        // Throws RecipeGenerationException with a message that is safe to show.
        Task<List<GeneratedRecipeDto>> GenerateAsync(GenerateRecipeDto request, IReadOnlyList<string> avoid, CancellationToken ct);
    }
}

namespace Fridge_Chef.Services
{
    public interface IRecipeService
    {
        // Returns 1 to request.Count recipes. Throws RecipeGenerationException with a message that is safe to show.
        Task<List<GeneratedRecipeDto>> GenerateAsync(GenerateRecipeDto request, CancellationToken ct);
    }
}

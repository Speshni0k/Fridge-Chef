namespace Fridge_Chef.DTOs.Recipes
{
    // The AI's whole answer: one or more recipes.
    public class GeneratedRecipeListDto
    {
        public List<GeneratedRecipeDto> Recipes { get; set; } = [];
    }
}

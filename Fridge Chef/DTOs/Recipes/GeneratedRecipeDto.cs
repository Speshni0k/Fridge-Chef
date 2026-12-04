namespace Fridge_Chef.DTOs.Recipes
{
    // The recipe as the AI returns it, after RecipeResponseParser has checked and trimmed it.
    public class GeneratedRecipeDto
    {
        public string Title { get; set; } = "";
        public string Summary { get; set; } = "";
        public int Minutes { get; set; }
        public List<string> Ingredients { get; set; } = [];
        public List<string> MissingIngredients { get; set; } = [];
        public List<string> Steps { get; set; } = [];
    }
}

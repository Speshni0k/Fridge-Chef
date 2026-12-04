namespace Fridge_Chef.ViewModels.Recipes
{
    public class RecipeListViewModel
    {
        public string? Query { get; set; }
        public int? MinStars { get; set; }
        public bool IsHistory { get; set; }
        public IReadOnlyList<Recipe> Recipes { get; set; } = [];
    }
}

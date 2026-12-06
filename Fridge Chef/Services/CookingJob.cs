namespace Fridge_Chef.Services
{
    // One "Cook something" press while Gemini works on it in the background.
    public class CookingJob
    {
        public required string OwnerId { get; init; }
        public required GenerateRecipeDto Form { get; init; }
        public DateTime StartedAt { get; } = DateTime.UtcNow;

        // Set once, when the chef is done: either the new recipe ids or a message for the user.
        public List<int>? RecipeIds { get; set; }
        public string? Error { get; set; }

        public bool IsDone => RecipeIds != null || Error != null;
    }
}

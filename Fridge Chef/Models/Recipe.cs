using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Fridge_Chef.Models
{
    // A recipe the AI made for one user. Only its owner can see or rate it. Every recipe stays in the history;
    // the ones the user keeps (saved or rated) are their favourites, shown under "My recipes".
    public class Recipe
    {
        public int Id { get; set; }

        [MaxLength(450)]
        public string OwnerId { get; set; } = "";
        public IdentityUser? Owner { get; set; }

        [MaxLength(120)]
        public string Title { get; set; } = "";

        [MaxLength(500)]
        public string Summary { get; set; } = "";

        // What the user typed, kept so they can see what the recipe was made from.
        [MaxLength(1000)]
        public string FridgeInput { get; set; } = "";

        public int Servings { get; set; }

        // The time limit the user asked for; Minutes is what the recipe actually takes.
        public int MaxMinutes { get; set; } = 30;
        public int Minutes { get; set; }

        public List<string> Ingredients { get; set; } = [];
        public List<string> MissingIngredients { get; set; } = [];
        public List<string> Steps { get; set; } = [];

        // 1 to 5, or null until the user rates it.
        public int? Stars { get; set; }

        public bool IsFavorite { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

using System.ComponentModel.DataAnnotations;

namespace Fridge_Chef.DTOs.Recipes
{
    // The "What's in your fridge?" form.
    public class GenerateRecipeDto
    {
        public const int MaxCount = 3;

        [Required(ErrorMessage = "List what you have.")]
        [StringLength(1000, MinimumLength = 3, ErrorMessage = "Use 3 to 1000 characters.")]
        [Display(Name = "What's in your fridge?")]
        public string Ingredients { get; set; } = "";

        [Range(1, 12)]
        public int Servings { get; set; } = 2;

        [Range(10, 240)]
        [Display(Name = "Time you have (minutes)")]
        public int MaxMinutes { get; set; } = 30;

        // How many different dishes to suggest in one go.
        [Range(1, MaxCount)]
        [Display(Name = "How many recipes")]
        public int Count { get; set; } = 1;
    }
}

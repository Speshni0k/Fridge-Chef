namespace Fridge_Chef.Services
{
    // The AI couldn't make a recipe. The message is written for the user, never a raw API error.
    public class RecipeGenerationException(string message, Exception? inner = null) : Exception(message, inner);
}

namespace Fridge_Chef.Services
{
    public interface ICookingService
    {
        // Starts making recipes in the background and returns the job id the "Cooking…" page polls.
        Guid Start(string ownerId, GenerateRecipeDto form);

        // Null when the id is unknown, expired or belongs to someone else.
        CookingJob? Find(Guid id, string ownerId);
    }
}

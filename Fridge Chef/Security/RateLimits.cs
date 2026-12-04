namespace Fridge_Chef.Security
{
    public static class RateLimits
    {
        // Each AI call costs money, so one account can only ask for a few recipes at a time.
        public const string Ai = "ai";
    }
}

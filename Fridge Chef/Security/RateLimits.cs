namespace Fridge_Chef.Security
{
    public static class RateLimits
    {
        // The free Gemini quota is small, so one account can only ask for a few recipes at a time.
        public const string Ai = "ai";

        // Identity pages whose form sends an email (confirmation or password reset).
        private static readonly string[] EmailForms =
            ["/Identity/Account/Register", "/Identity/Account/ForgotPassword", "/Identity/Account/ResendEmailConfirmation"];

        public static bool SendsEmail(HttpRequest request) =>
            HttpMethods.IsPost(request.Method) &&
            EmailForms.Any(p => request.Path.Equals(p, StringComparison.OrdinalIgnoreCase));
    }
}

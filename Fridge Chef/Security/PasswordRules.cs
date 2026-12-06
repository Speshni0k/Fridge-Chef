using Microsoft.AspNetCore.Identity;

namespace Fridge_Chef.Security
{
    // Identity's password rules, as hints under the password field and as an HTML pattern,
    // so the browser can tick the field off (CSS only, no JavaScript) before the form is sent.
    public static class PasswordRules
    {
        public static List<string> Hints(PasswordOptions o)
        {
            List<string> hints = [$"At least {o.RequiredLength} characters"];
            if (o.RequireUppercase) hints.Add("An uppercase letter (A–Z)");
            if (o.RequireLowercase) hints.Add("A lowercase letter (a–z)");
            if (o.RequireDigit) hints.Add("A number (0–9)");
            if (o.RequireNonAlphanumeric) hints.Add("A symbol, like ! ? # or -");
            return hints;
        }

        // shortcut: ASCII letters only, so "é" counts as a symbol here while Identity calls it a letter;
        // the server still checks and names what's missing.
        public static string Pattern(PasswordOptions o) =>
            (o.RequireUppercase ? "(?=.*[A-Z])" : "") +
            (o.RequireLowercase ? "(?=.*[a-z])" : "") +
            (o.RequireDigit ? "(?=.*[0-9])" : "") +
            (o.RequireNonAlphanumeric ? "(?=.*[^A-Za-z0-9])" : "") +
            $".{{{o.RequiredLength},}}";
    }
}

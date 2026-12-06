using System.Text.RegularExpressions;
using Fridge_Chef.Security;
using Microsoft.AspNetCore.Identity;

namespace Fridge_Chef.Tests
{
    public class PasswordRulesTests
    {
        // Identity's defaults plus the site's length of 8, as Program.cs sets them.
        private static readonly PasswordOptions Site = new() { RequiredLength = 8 };

        // Browsers anchor the pattern to the whole value, so the test does too.
        private static bool Matches(string password) => Regex.IsMatch(password, "^(?:" + PasswordRules.Pattern(Site) + ")$");

        [Theory]
        [InlineData("Tomato-42", true)]
        [InlineData("tomato-42", false)] // no uppercase
        [InlineData("TOMATO-42", false)] // no lowercase
        [InlineData("Tomato-xx", false)] // no number
        [InlineData("Tomato42", false)]  // no symbol
        [InlineData("To-4", false)]      // too short
        public void PatternFollowsIdentityRules(string password, bool ok) => Assert.Equal(ok, Matches(password));

        [Fact]
        public void HintsListEveryRule() => Assert.Equal(5, PasswordRules.Hints(Site).Count);

        [Fact]
        public void LooserRulesGiveFewerHints() =>
            Assert.Equal(["At least 6 characters"], PasswordRules.Hints(new PasswordOptions
                { RequiredLength = 6, RequireDigit = false, RequireLowercase = false, RequireUppercase = false, RequireNonAlphanumeric = false }));
    }
}

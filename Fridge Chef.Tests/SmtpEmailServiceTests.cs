using Fridge_Chef.Services;

namespace Fridge_Chef.Tests
{
    public class SmtpEmailServiceTests
    {
        [Fact]
        public void IdentityLinkBecomesBareDecodedUrl()
        {
            const string html = "Please confirm your account by <a href='https://localhost:8443/Identity/Account/ConfirmEmail?userId=abc&amp;code=x%2By'>clicking here</a>.";
            var text = SmtpEmailService.ToPlainText("Confirm your email", html);
            Assert.Contains("https://localhost:8443/Identity/Account/ConfirmEmail?userId=abc&code=x%2By", text);
            Assert.DoesNotContain("<a", text);
            Assert.DoesNotContain("&amp;", text);
        }

        [Fact]
        public void MessageWithoutLinkLosesTags()
        {
            Assert.Equal("Hello & bye", SmtpEmailService.ToPlainText("s", "<p>Hello &amp; bye</p>"));
        }
    }
}

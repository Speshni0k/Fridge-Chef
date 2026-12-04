using Fridge_Chef.Security;
using Microsoft.AspNetCore.Http;

namespace Fridge_Chef.Tests
{
    public class RateLimitsTests
    {
        private static HttpRequest Request(string method, string path)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Method = method;
            ctx.Request.Path = path;
            return ctx.Request;
        }

        [Theory]
        [InlineData("POST", "/Identity/Account/ForgotPassword", true)]
        [InlineData("POST", "/identity/account/register", true)]
        [InlineData("POST", "/Identity/Account/ResendEmailConfirmation", true)]
        [InlineData("GET", "/Identity/Account/ForgotPassword", false)]
        [InlineData("POST", "/Identity/Account/Login", false)]
        [InlineData("POST", "/Recipes/New", false)]
        public void OnlyEmailFormPostsGetTheMailLimit(string method, string path, bool expected) =>
            Assert.Equal(expected, RateLimits.SendsEmail(Request(method, path)));
    }
}

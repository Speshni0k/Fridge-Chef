using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Fridge_Chef.Security
{
    // Identity's built-in login page calls PasswordSignInAsync with lockoutOnFailure: false, so the lockout
    // settings (5 tries, 15 minutes) would never apply. This forces failed passwords to count everywhere.
    public class LockoutSignInManager(
        UserManager<IdentityUser> userManager,
        IHttpContextAccessor contextAccessor,
        IUserClaimsPrincipalFactory<IdentityUser> claimsFactory,
        IOptions<IdentityOptions> optionsAccessor,
        ILogger<SignInManager<IdentityUser>> logger,
        IAuthenticationSchemeProvider schemes,
        IUserConfirmation<IdentityUser> confirmation)
        : SignInManager<IdentityUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
    {
        public override Task<SignInResult> PasswordSignInAsync(string userName, string password, bool isPersistent, bool lockoutOnFailure) =>
            base.PasswordSignInAsync(userName, password, isPersistent, lockoutOnFailure: true);

        public override Task<SignInResult> PasswordSignInAsync(IdentityUser user, string password, bool isPersistent, bool lockoutOnFailure) =>
            base.PasswordSignInAsync(user, password, isPersistent, lockoutOnFailure: true);
    }
}

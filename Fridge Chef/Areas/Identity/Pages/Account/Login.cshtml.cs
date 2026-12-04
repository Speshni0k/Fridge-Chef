using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Fridge_Chef.Areas.Identity.Pages.Account
{
    // Replaces Identity's page, which also showed an empty "log in with another service" block we don't use.
    [AllowAnonymous]
    public class LoginModel(SignInManager<IdentityUser> signIn) : PageModel
    {
        [BindProperty]
        public LoginDto Input { get; set; } = new();

        public string? ReturnUrl { get; private set; }

        public void OnGet(string? returnUrl) => ReturnUrl = returnUrl;

        public async Task<IActionResult> OnPostAsync(string? returnUrl)
        {
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return Page();

            // Accounts use the email as the user name; LockoutSignInManager counts failures towards lockout.
            var result = await signIn.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "~/");
            if (result.RequiresTwoFactor) return RedirectToPage("./LoginWith2fa", new { ReturnUrl = returnUrl, Input.RememberMe });
            if (result.IsLockedOut) return RedirectToPage("./Lockout");

            // One message for every failure: Identity rejects unconfirmed accounts before checking the password,
            // so a separate "confirm your email" message would reveal which emails are registered.
            ModelState.AddModelError(string.Empty, "Wrong email or password. New account? Confirm your email first.");
            return Page();
        }
    }
}

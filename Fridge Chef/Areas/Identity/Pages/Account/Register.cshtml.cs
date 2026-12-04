using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Fridge_Chef.Areas.Identity.Pages.Account
{
    // Replaces Identity's page, which also showed an empty "register with another service" block we don't use.
    [AllowAnonymous]
    public class RegisterModel(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, IEmailSender email) : PageModel
    {
        [BindProperty]
        public RegisterDto Input { get; set; } = new();

        public string? ReturnUrl { get; private set; }

        public void OnGet(string? returnUrl) => ReturnUrl = returnUrl;

        public async Task<IActionResult> OnPostAsync(string? returnUrl)
        {
            ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return Page();

            var user = new IdentityUser { UserName = Input.Email, Email = Input.Email };
            var result = await users.CreateAsync(user, Input.Password);
            var confirmFirst = users.Options.SignIn.RequireConfirmedAccount;

            // With email confirmation on, a taken email gets the same "check your inbox" answer,
            // so the form can't be used to find out who has an account.
            if (!result.Succeeded && confirmFirst && result.Errors.All(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
                return RedirectToPage("./RegisterConfirmation", new { email = Input.Email, returnUrl });

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            if (!confirmFirst)
            {
                await signIn.SignInAsync(user, isPersistent: false);
                return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "~/");
            }

            var token = await users.GenerateEmailConfirmationTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Page("/Account/ConfirmEmail", null, new { area = "Identity", userId = user.Id, code, returnUrl }, Request.Scheme)!;
            await email.SendEmailAsync(Input.Email, "Confirm your email",
                $"Confirm your Fridge Chef account by <a href='{HtmlEncoder.Default.Encode(link)}'>clicking here</a>.");
            return RedirectToPage("./RegisterConfirmation", new { email = Input.Email, returnUrl });
        }
    }
}

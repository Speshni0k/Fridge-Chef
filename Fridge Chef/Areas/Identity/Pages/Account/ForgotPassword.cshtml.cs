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
    // Replaces Identity's page: the email links straight to our reset page, which only asks for the new password.
    [AllowAnonymous]
    public class ForgotPasswordModel(UserManager<IdentityUser> users, IEmailSender email) : PageModel
    {
        [BindProperty]
        public ForgotPasswordDto Input { get; set; } = new();

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            // Same answer whether the account exists or not, so the form can't be used to find registered emails.
            // Unconfirmed accounts get the link too (Identity's own page silently sent nothing to them);
            // using it proves the user owns the inbox, so ResetPassword confirms the email as well.
            var user = await users.FindByEmailAsync(Input.Email);
            if (user != null)
            {
                var token = await users.GeneratePasswordResetTokenAsync(user);
                var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var link = Url.Page("/Account/ResetPassword", null, new { area = "Identity", userId = user.Id, code }, Request.Scheme)!;
                await email.SendEmailAsync(Input.Email, "Reset your password",
                    $"Reset your password by <a href='{HtmlEncoder.Default.Encode(link)}'>clicking here</a>.");
            }
            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}

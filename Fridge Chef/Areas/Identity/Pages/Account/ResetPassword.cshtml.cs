using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Fridge_Chef.Areas.Identity.Pages.Account
{
    // Opened from the reset email: the user only types the new password twice and is logged straight in.
    [AllowAnonymous]
    public class ResetPasswordModel(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) : PageModel
    {
        [BindProperty]
        public ResetPasswordDto Input { get; set; } = new();

        public bool LinkBroken { get; private set; }

        public IActionResult OnGet(string? userId, string? code)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code)) LinkBroken = true;
            else Input = new ResetPasswordDto { UserId = userId, Code = code };
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await users.FindByIdAsync(Input.UserId);
            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Input.Code));
            }
            catch (FormatException)
            {
                token = "";
            }
            if (user == null || token.Length == 0) return Broken();

            var result = await users.ResetPasswordAsync(user, token, Input.Password);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))) return Broken();
                foreach (var e in result.Errors) ModelState.AddModelError("Input.Password", e.Description);
                return Page();
            }

            // The link came by email, so the user owns that inbox: no separate confirmation needed any more.
            if (!await users.IsEmailConfirmedAsync(user))
            {
                user.EmailConfirmed = true;
                await users.UpdateAsync(user);
            }

            // A lockout from wrong passwords ends with the reset: the user just proved they own the email.
            var lockoutEnd = await users.GetLockoutEndDateAsync(user);
            if (lockoutEnd != null && lockoutEnd < DateTimeOffset.UtcNow.AddDays(1))
            {
                await users.SetLockoutEndDateAsync(user, null);
                await users.ResetAccessFailedCountAsync(user);
            }

            if (await users.IsLockedOutAsync(user) || !await signIn.CanSignInAsync(user))
                return RedirectToPage("./ResetPasswordConfirmation");

            await signIn.SignInAsync(user, isPersistent: false);
            TempData["StatusMessage"] = "Your password has been changed and you're logged in.";
            return RedirectToPage("/Account/Manage/Index", new { area = "Identity" });
        }

        private PageResult Broken()
        {
            LinkBroken = true;
            return Page();
        }
    }
}

using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QRCoder;

namespace Fridge_Chef.Areas.Identity.Pages.Account.Manage
{
    // Replaces Identity's page, whose QR code needs JavaScript; here the QR is a PNG drawn on the server.
    public class EnableAuthenticatorModel(UserManager<IdentityUser> users) : PageModel
    {
        private const string Issuer = "Fridge Chef";

        [BindProperty]
        public EnableAuthenticatorDto Input { get; set; } = new();

        public string SharedKey { get; private set; } = "";
        public string QrCodeDataUri { get; private set; } = "";

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await users.GetUserAsync(User);
            if (user == null) return NotFound();
            await LoadKeyAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await users.GetUserAsync(User);
            if (user == null) return NotFound();
            if (!ModelState.IsValid)
            {
                await LoadKeyAsync(user);
                return Page();
            }

            var code = Input.Code.Replace(" ", "").Replace("-", "");
            if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code))
            {
                ModelState.AddModelError("Input.Code", "That code is wrong. Type the 6 digits your app shows right now.");
                await LoadKeyAsync(user);
                return Page();
            }

            await users.SetTwoFactorEnabledAsync(user, true);
            if (await users.CountRecoveryCodesAsync(user) == 0)
            {
                var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
                TempData["RecoveryCodes"] = codes!.ToArray();
                return RedirectToPage("./ShowRecoveryCodes");
            }
            TempData["StatusMessage"] = "Your authenticator app has been verified.";
            return RedirectToPage("./TwoFactorAuthentication");
        }

        private async Task LoadKeyAsync(IdentityUser user)
        {
            var key = await users.GetAuthenticatorKeyAsync(user);
            if (string.IsNullOrEmpty(key))
            {
                await users.ResetAuthenticatorKeyAsync(user);
                key = await users.GetAuthenticatorKeyAsync(user);
            }
            SharedKey = FormatKey(key!);

            var email = await users.GetEmailAsync(user);
            var uri = $"otpauth://totp/{UrlEncoder.Default.Encode(Issuer)}:{UrlEncoder.Default.Encode(email!)}" +
                      $"?secret={key}&issuer={UrlEncoder.Default.Encode(Issuer)}&digits=6";
            using var data = QRCodeGenerator.GenerateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
            var png = new PngByteQRCode(data).GetGraphic(6);
            QrCodeDataUri = "data:image/png;base64," + Convert.ToBase64String(png);
        }

        // "abcd efgh ..." groups of four are easier to type by hand.
        private static string FormatKey(string key)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < key.Length; i += 4)
                sb.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
            return sb.ToString().TrimEnd().ToLowerInvariant();
        }
    }
}

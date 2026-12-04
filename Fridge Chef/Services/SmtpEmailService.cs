using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Fridge_Chef.Services
{
    // Sends Identity's emails (confirm account, reset password) through any SMTP server,
    // e.g. Brevo, Mailgun or Gmail with an app password. Settings come from secrets.json or environment:
    // "Smtp": { "Host": "...", "Port": 587, "User": "...", "Password": "...", "From": "no-reply@your-site" }
    public partial class SmtpEmailService(IConfiguration config, ILogger<SmtpEmailService> logger) : IEmailSender
    {
        public static bool IsConfigured(IConfiguration config) => !string.IsNullOrWhiteSpace(config["Smtp:Host"]);

        [GeneratedRegex("href=['\"]([^'\"]+)['\"]")]
        private static partial Regex Link();

        [GeneratedRegex("<[^>]+>")]
        private static partial Regex Tag();

        // Identity sends "Please confirm your account by <a href='...'>clicking here</a>." Turn it into text with a bare link.
        public static string ToPlainText(string subject, string html)
        {
            var link = Link().Match(html);
            if (!link.Success) return WebUtility.HtmlDecode(Tag().Replace(html, ""));
            return $"{subject}\n\nOpen this link in the browser on the device where you use the site:\n\n" +
                   $"{WebUtility.HtmlDecode(link.Groups[1].Value)}\n\nIf you didn't ask for this, ignore this email.\n";
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var s = config.GetSection("Smtp");
            // Plain text on purpose: mail services rewrite links in HTML emails to count clicks, which would send
            // the one-time confirmation/reset token through their servers.
            using var message = new MailMessage(s["From"] ?? s["User"]!, email, subject, ToPlainText(subject, htmlMessage)) { IsBodyHtml = false };
            message.Headers.Add("X-Mailin-Track", "0");
            message.Headers.Add("X-Mailin-Track-Clicks", "0");
            message.Headers.Add("X-Mailin-Track-Opens", "0");
            using var client = new SmtpClient(s["Host"], s.GetValue("Port", 587))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(s["User"], s["Password"]),
            };
            try
            {
                await client.SendMailAsync(message);
            }
            catch (SmtpException e)
            {
                // Don't show mail server details to the visitor; the page says the email was sent either way.
                logger.LogError(e, "Could not send \"{Subject}\" email.", subject);
            }
        }
    }
}

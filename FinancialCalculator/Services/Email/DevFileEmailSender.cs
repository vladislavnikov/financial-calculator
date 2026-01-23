using Microsoft.AspNetCore.Identity.UI.Services;
using System.Text.RegularExpressions;

namespace FinancialCalculator.Services.Email
{
    public class DevFileEmailSender : IEmailSender
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DevFileEmailSender> _logger;

        public DevFileEmailSender(IWebHostEnvironment env, ILogger<DevFileEmailSender> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            var dir = Path.Combine(_env.ContentRootPath, "App_Data", "emails");
            Directory.CreateDirectory(dir);

            var safeEmail = new string((email ?? "unknown")
                .Select(ch => char.IsLetterOrDigit(ch) ? ch : '_')
                .ToArray());

            var baseName = $"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}_{safeEmail}";

            // Write only TXT (no HTML files). Includes decoded link when present.
            var decodedUrl = TryExtractFirstHref(htmlMessage);
            var txtPath = Path.Combine(dir, $"{baseName}.email.txt");

            await System.IO.File.WriteAllTextAsync(
                txtPath,
                $"To: {email}{Environment.NewLine}" +
                $"Subject: {subject}{Environment.NewLine}" +
                $"GeneratedUtc: {DateTime.UtcNow:O}{Environment.NewLine}" +
                $"Link: {(decodedUrl ?? string.Empty)}{Environment.NewLine}" +
                $"{Environment.NewLine}" +
                $"{htmlMessage}{Environment.NewLine}"
            );

            _logger.LogInformation("Email captured to {FilePath}", txtPath);
        }

        private static string? TryExtractFirstHref(string html)
        {
            // Supports href='...' and href="..."
            var m = Regex.Match(
                html,
                "href\\s*=\\s*(?<q>['\\\"])(?<u>.*?)(\\k<q>)",
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );

            if (m.Success)
                return System.Net.WebUtility.HtmlDecode(m.Groups["u"].Value);

            return null;
        }
    }
}


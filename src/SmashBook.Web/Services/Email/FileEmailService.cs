using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace SmashBook.Web.Services.Email;

/// <summary>
/// Tryb deweloperski: każda wiadomość jest zapisywana jako plik HTML w katalogu
/// <see cref="EmailOptions.PickupDirectory"/>, więc można ją otworzyć w przeglądarce.
/// </summary>
public sealed partial class FileEmailService(
    IOptions<EmailOptions> options,
    IWebHostEnvironment environment,
    TimeProvider clock,
    ILogger<FileEmailService> logger) : IEmailService
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var directory = Path.IsPathRooted(options.Value.PickupDirectory)
            ? options.Value.PickupDirectory
            : Path.Combine(environment.ContentRootPath, options.Value.PickupDirectory);

        Directory.CreateDirectory(directory);

        var now = clock.GetLocalNow();
        var slug = SlugRegex().Replace(message.Subject.ToLowerInvariant(), "-").Trim('-');
        var fileName = $"{now:yyyyMMdd-HHmmss-fff}-{slug}.html";
        var path = Path.Combine(directory, fileName);

        var html = new StringBuilder()
            .AppendLine("<!DOCTYPE html>")
            .AppendLine("<html lang=\"pl\"><head><meta charset=\"utf-8\">")
            .AppendLine($"<title>{WebUtility.HtmlEncode(message.Subject)}</title></head>")
            .AppendLine("<body style=\"margin:0;background:#e9eef5;font-family:Segoe UI,Arial,sans-serif;\">")
            .AppendLine("<div style=\"max-width:640px;margin:0 auto;padding:16px 24px;font-size:13px;color:#475569;\">")
            .AppendLine($"<div><strong>Od:</strong> {WebUtility.HtmlEncode(options.Value.FromName)} &lt;{WebUtility.HtmlEncode(options.Value.FromAddress)}&gt;</div>")
            .AppendLine($"<div><strong>Do:</strong> {WebUtility.HtmlEncode(message.ToName)} &lt;{WebUtility.HtmlEncode(message.To)}&gt;</div>")
            .AppendLine($"<div><strong>Temat:</strong> {WebUtility.HtmlEncode(message.Subject)}</div>")
            .AppendLine($"<div><strong>Data:</strong> {now:yyyy-MM-dd HH:mm}</div>")
            .AppendLine("</div>")
            .AppendLine(message.HtmlBody)
            .AppendLine("</body></html>")
            .ToString();

        await File.WriteAllTextAsync(path, html, Encoding.UTF8, ct);
        logger.LogInformation("E-mail „{Subject}” do {To} zapisany w {Path}.", message.Subject, message.To, path);
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex SlugRegex();
}

using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace SmashBook.Web.Services.Email;

/// <summary>
/// Wysyłka przez dowolny serwer SMTP (np. Gmail, Mailtrap, SendGrid SMTP relay).
/// </summary>
public sealed class SmtpEmailService(IOptions<EmailOptions> options, ILogger<SmtpEmailService> logger) : IEmailService
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var settings = options.Value;

        using var client = new SmtpClient(settings.Smtp.Host, settings.Smtp.Port)
        {
            EnableSsl = settings.Smtp.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(settings.Smtp.UserName))
        {
            client.Credentials = new NetworkCredential(settings.Smtp.UserName, settings.Smtp.Password);
        }

        using var mail = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = message.Subject,
            Body = message.HtmlBody,
            IsBodyHtml = true
        };
        mail.To.Add(new MailAddress(message.To, message.ToName));

        await client.SendMailAsync(mail, ct);
        logger.LogInformation("E-mail „{Subject}” wysłany do {To}.", message.Subject, message.To);
    }
}

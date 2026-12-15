namespace SmashBook.Web.Services.Email;

public sealed record EmailMessage(string To, string ToName, string Subject, string HtmlBody);

/// <summary>Abstrakcja wysyłki wiadomości – pozwala podmienić SMTP na zapis do pliku.</summary>
public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}

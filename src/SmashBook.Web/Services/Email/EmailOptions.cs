namespace SmashBook.Web.Services.Email;

/// <summary>Konfiguracja sekcji "Email" w appsettings.json.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>"File" – zapis wiadomości do katalogu (tryb deweloperski), "Smtp" – wysyłka przez serwer SMTP.</summary>
    public string Provider { get; set; } = "File";

    public string FromAddress { get; set; } = "rezerwacje@smashbook.test";

    public string FromName { get; set; } = "SmashBook";

    /// <summary>Adres, na który trafiają powiadomienia o nowych rezerwacjach.</summary>
    public string? AdminAddress { get; set; }

    /// <summary>Katalog wiadomości w trybie "File" (względny wobec katalogu aplikacji).</summary>
    public string PickupDirectory { get; set; } = "App_Data/mails";

    /// <summary>Publiczny adres aplikacji używany w linkach w wiadomościach.</summary>
    public string PublicUrl { get; set; } = "http://localhost:5080";

    public SmtpOptions Smtp { get; set; } = new();
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? UserName { get; set; }
    public string? Password { get; set; }
}

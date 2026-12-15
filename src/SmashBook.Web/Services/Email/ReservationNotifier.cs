using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmashBook.Web.Data;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;

namespace SmashBook.Web.Services.Email;

public sealed class ReservationNotifier(
    AppDbContext db,
    IEmailService emailService,
    IOptions<EmailOptions> options,
    ILogger<ReservationNotifier> logger) : IReservationNotifier
{
    private string BaseUrl => options.Value.PublicUrl.TrimEnd('/');

    public async Task ReservationCreatedAsync(int reservationId, CancellationToken ct = default)
    {
        var reservation = await LoadAsync(reservationId, ct);
        if (reservation is null)
        {
            return;
        }

        await SendToCustomerAsync(reservation,
            subject: $"Otrzymaliśmy rezerwację: {reservation.Service.Name}",
            heading: "Rezerwacja przyjęta",
            intro: $"Cześć {reservation.User.FirstName}! Twoja rezerwacja czeka na potwierdzenie recepcji. Wyślemy kolejną wiadomość, gdy zmieni się jej status.",
            actionText: "Zobacz moje rezerwacje",
            actionUrl: $"{BaseUrl}/Reservations",
            ct: ct);

        var adminAddress = options.Value.AdminAddress;
        if (!string.IsNullOrWhiteSpace(adminAddress))
        {
            var body = EmailTemplates.Render(
                heading: "Nowa rezerwacja do zatwierdzenia",
                intro: $"{reservation.User.FullName} ({reservation.User.Email}) zarezerwował(a) termin.",
                details: Details(reservation),
                actionText: "Otwórz panel rezerwacji",
                actionUrl: $"{BaseUrl}/Admin/Reservations?status=Pending");

            await SendSafeAsync(new EmailMessage(adminAddress, "Recepcja SmashBook",
                $"Nowa rezerwacja: {reservation.Service.Name}, {reservation.Date.ToShortDate()} {reservation.Date.ToHourMinute()}", body), ct);
        }
    }

    public async Task ReservationRescheduledAsync(int reservationId, CancellationToken ct = default)
    {
        var reservation = await LoadAsync(reservationId, ct);
        if (reservation is null)
        {
            return;
        }

        await SendToCustomerAsync(reservation,
            subject: $"Zmieniono termin rezerwacji: {reservation.Service.Name}",
            heading: "Nowy termin zapisany",
            intro: "Zmieniłeś termin rezerwacji. Nowy termin czeka na potwierdzenie recepcji.",
            actionText: "Zobacz moje rezerwacje",
            actionUrl: $"{BaseUrl}/Reservations",
            ct: ct);
    }

    public async Task ReservationCancelledAsync(int reservationId, CancellationToken ct = default)
    {
        var reservation = await LoadAsync(reservationId, ct);
        if (reservation is null)
        {
            return;
        }

        await SendToCustomerAsync(reservation,
            subject: $"Rezerwacja anulowana: {reservation.Service.Name}",
            heading: "Rezerwacja anulowana",
            intro: "Anulowaliśmy rezerwację zgodnie z Twoją prośbą. Termin wrócił do puli wolnych godzin.",
            actionText: "Zarezerwuj inny termin",
            actionUrl: $"{BaseUrl}/rezerwuj/{reservation.ServiceId}",
            ct: ct);
    }

    public async Task ReservationStatusChangedAsync(int reservationId, CancellationToken ct = default)
    {
        var reservation = await LoadAsync(reservationId, ct);
        if (reservation is null)
        {
            return;
        }

        if (reservation.Status == ReservationStatus.Approved)
        {
            await SendToCustomerAsync(reservation,
                subject: $"Rezerwacja potwierdzona: {reservation.Service.Name}",
                heading: "Do zobaczenia na korcie!",
                intro: "Recepcja potwierdziła Twoją rezerwację. Prosimy o przybycie 10 minut przed czasem.",
                actionText: "Zobacz moje rezerwacje",
                actionUrl: $"{BaseUrl}/Reservations",
                ct: ct);
        }
        else if (reservation.Status == ReservationStatus.Rejected)
        {
            await SendToCustomerAsync(reservation,
                subject: $"Rezerwacja odrzucona: {reservation.Service.Name}",
                heading: "Nie możemy przyjąć tej rezerwacji",
                intro: "Recepcja odrzuciła rezerwację. Wybierz inny termin – wolne godziny znajdziesz w formularzu rezerwacji.",
                actionText: "Wybierz inny termin",
                actionUrl: $"{BaseUrl}/rezerwuj/{reservation.ServiceId}",
                ct: ct);
        }
    }

    private Task<Reservation?> LoadAsync(int reservationId, CancellationToken ct) =>
        db.Reservations
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.Service)
            .Include(r => r.TimeSlot)
            .FirstOrDefaultAsync(r => r.Id == reservationId, ct);

    private async Task SendToCustomerAsync(Reservation reservation, string subject, string heading, string intro,
        string actionText, string actionUrl, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reservation.User.Email))
        {
            return;
        }

        var body = EmailTemplates.Render(heading, intro, Details(reservation), actionText, actionUrl,
            footnote: "Rezerwację możesz zmienić lub anulować w zakładce „Moje rezerwacje” do momentu jej rozpoczęcia.");

        await SendSafeAsync(new EmailMessage(reservation.User.Email, reservation.User.FullName, subject, body), ct);
    }

    private static IEnumerable<(string Label, string Value)> Details(Reservation reservation)
    {
        yield return ("Usługa", reservation.Service.Name);
        yield return ("Termin", $"{reservation.TimeSlot.StartTime.ToLongDate()}, {reservation.TimeSlot.StartTime.ToTimeRange(reservation.TimeSlot.EndTime)}");
        yield return ("Cena", reservation.TotalPrice.ToPln());
        yield return ("Status", reservation.Status.ToDisplayName());
        yield return ("Numer rezerwacji", $"#{reservation.Id}");

        if (!string.IsNullOrWhiteSpace(reservation.Notes))
        {
            yield return ("Twoja uwaga", reservation.Notes);
        }

        if (!string.IsNullOrWhiteSpace(reservation.AdminComment))
        {
            yield return ("Komentarz recepcji", reservation.AdminComment);
        }
    }

    /// <summary>Błąd wysyłki nie może przerwać procesu rezerwacji – zostaje zapisany w logu.</summary>
    private async Task SendSafeAsync(EmailMessage message, CancellationToken ct)
    {
        try
        {
            await emailService.SendAsync(message, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Nie udało się wysłać wiadomości „{Subject}” do {To}.", message.Subject, message.To);
        }
    }
}

using System.Globalization;

namespace SmashBook.Web.Infrastructure;

/// <summary>
/// Formatowanie kwot i dat w konwencji polskiej, używane w widokach i e-mailach.
/// </summary>
public static class FormatExtensions
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    /// <summary>90 → "90 zł", 79.5 → "79,50 zł".</summary>
    public static string ToPln(this decimal value) =>
        value.ToString(value % 1 == 0 ? "C0" : "C2", Polish);

    public static string ToHourMinute(this DateTime value) => value.ToString("HH:mm", Polish);

    public static string ToTimeRange(this DateTime start, DateTime end) =>
        $"{start.ToHourMinute()}–{end.ToHourMinute()}";

    /// <summary>"wtorek, 15 grudnia 2026".</summary>
    public static string ToLongDate(this DateTime value) => value.ToString("dddd, d MMMM yyyy", Polish);

    /// <summary>"15.12.2026".</summary>
    public static string ToShortDate(this DateTime value) => value.ToString("dd.MM.yyyy", Polish);

    /// <summary>"Dziś", "Jutro" albo "Czwartek, 17 grudnia".</summary>
    public static string ToRelativeDay(this DateTime value, DateTime now)
    {
        var days = (value.Date - now.Date).Days;
        return days switch
        {
            0 => "Dziś",
            1 => "Jutro",
            -1 => "Wczoraj",
            _ => value.ToString("dddd, d MMMM", Polish).Capitalize()
        };
    }

    /// <summary>60 → "1 h", 90 → "1 h 30 min", 45 → "45 min".</summary>
    public static string ToDuration(this int minutes) => minutes switch
    {
        < 60 => $"{minutes} min",
        _ when minutes % 60 == 0 => $"{minutes / 60} h",
        _ => $"{minutes / 60} h {minutes % 60} min"
    };

    public static string Capitalize(this string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpper(value[0], Polish) + value[1..];

    /// <summary>Odmiana rzeczownika po liczebniku: 1 termin, 2 terminy, 5 terminów.</summary>
    public static string Plural(this int count, string one, string few, string many)
    {
        var lastTwo = Math.Abs(count) % 100;
        var last = lastTwo % 10;
        var word = count == 1 ? one
            : last is >= 2 and <= 4 && lastTwo is < 12 or > 14 ? few
            : many;
        return $"{count} {word}";
    }
}

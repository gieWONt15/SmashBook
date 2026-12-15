using System.Net;
using System.Text;

namespace SmashBook.Web.Services.Email;

/// <summary>
/// Prosty szablon HTML wiadomości (style inline – wymagane przez klientów pocztowych).
/// </summary>
public static class EmailTemplates
{
    private const string Navy = "#16325c";
    private const string Ball = "#d7f24a";

    public static string Render(
        string heading,
        string intro,
        IEnumerable<(string Label, string Value)> details,
        string? actionText = null,
        string? actionUrl = null,
        string? footnote = null)
    {
        var rows = new StringBuilder();
        foreach (var (label, value) in details)
        {
            rows.Append("<tr>")
                .Append("<td style=\"padding:8px 0;color:#64748b;width:38%;vertical-align:top;\">").Append(Encode(label)).Append("</td>")
                .Append("<td style=\"padding:8px 0;color:#0f172a;font-weight:600;\">").Append(Encode(value)).Append("</td>")
                .Append("</tr>");
        }

        var button = actionText is null || actionUrl is null
            ? string.Empty
            : $"""
              <p style="margin:28px 0 8px;">
                <a href="{Encode(actionUrl)}" style="display:inline-block;background:{Navy};color:#ffffff;text-decoration:none;padding:12px 22px;border-radius:8px;font-weight:600;">{Encode(actionText)}</a>
              </p>
              """;

        var note = footnote is null
            ? string.Empty
            : $"""<p style="margin:20px 0 0;color:#64748b;font-size:13px;">{Encode(footnote)}</p>""";

        return $"""
            <div style="max-width:640px;margin:0 auto 32px;background:#ffffff;border-radius:12px;overflow:hidden;font-family:Segoe UI,Arial,sans-serif;">
              <div style="background:{Navy};padding:20px 28px;border-bottom:4px solid {Ball};">
                <span style="color:#ffffff;font-size:20px;font-weight:700;letter-spacing:.5px;">SmashBook</span>
                <span style="color:#c7d2e4;font-size:13px;margin-left:8px;">Klub tenisowy</span>
              </div>
              <div style="padding:28px;">
                <h1 style="margin:0 0 12px;font-size:22px;color:#0f172a;">{Encode(heading)}</h1>
                <p style="margin:0 0 20px;color:#334155;line-height:1.55;">{Encode(intro)}</p>
                <table style="width:100%;border-collapse:collapse;border-top:1px solid #e2e8f0;border-bottom:1px solid #e2e8f0;font-size:14px;">{rows}</table>
                {button}
                {note}
              </div>
              <div style="background:#f1f5f9;padding:14px 28px;color:#94a3b8;font-size:12px;">
                Wiadomość wygenerowana automatycznie przez system rezerwacji SmashBook.
              </div>
            </div>
            """;
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}

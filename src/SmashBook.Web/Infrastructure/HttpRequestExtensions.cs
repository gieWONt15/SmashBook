namespace SmashBook.Web.Infrastructure;

public static class HttpRequestExtensions
{
    /// <summary>Czy żądanie zostało wysłane z JavaScriptu (fetch/XHR) z nagłówkiem X-Requested-With.</summary>
    public static bool IsAjaxRequest(this HttpRequest request) =>
        request.Headers["X-Requested-With"] == "XMLHttpRequest";
}

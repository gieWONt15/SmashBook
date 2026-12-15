namespace SmashBook.Web.ViewModels;

public sealed class ErrorViewModel
{
    public int StatusCode { get; init; } = 500;
    public string? RequestId { get; init; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

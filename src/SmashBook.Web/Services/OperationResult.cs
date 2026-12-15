namespace SmashBook.Web.Services;

/// <summary>
/// Wynik operacji biznesowej: sukces (opcjonalnie z Id) albo komunikat błędu dla użytkownika.
/// </summary>
public sealed record OperationResult(bool Succeeded, string? Error = null, int? Id = null)
{
    public static OperationResult Success(int? id = null) => new(true, null, id);

    public static OperationResult Failure(string error) => new(false, error);
}

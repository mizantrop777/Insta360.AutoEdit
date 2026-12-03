namespace Insta360.AutoEdit.MobileCompat.Templates;

public sealed class TemplateApiException(
    int code,
    string? message,
    string? requestId) : Exception(message ?? $"Insta360 template API returned {code}.")
{
    public int Code { get; } = code;

    public string? RequestId { get; } = requestId;
}

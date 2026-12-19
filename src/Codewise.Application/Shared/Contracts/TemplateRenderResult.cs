namespace Codewise.Application.Shared.Contracts;

public sealed record TemplateRenderResult(
    bool IsValid,
    string? Content,
    string? RelativePath,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> UnusedPlaceholders)
{
    public static TemplateRenderResult Invalid(IReadOnlyList<string> errors) =>
        new(false, null, null, errors, []);
}

namespace Codewise.Application.SoftwareArchitecture.Contracts;

/// <summary>
/// Result of rendering a component type template with the placeholder values a capability slot
/// forces. Placeholders the slot does not force are replaced with visible markers in the
/// rendered content and returned in <see cref="UnforcedPlaceholders"/> so the UI can show what
/// still has to be provided by the component bound to the slot.
/// </summary>
public sealed record ComponentPreviewResult(
    bool IsValid,
    string? Content,
    string? RelativePath,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> UnusedPlaceholders,
    IReadOnlyList<DeclaredPlaceholder> UnforcedPlaceholders);

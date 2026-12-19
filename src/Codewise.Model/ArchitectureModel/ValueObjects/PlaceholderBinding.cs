using Codewise.Model.Shared;

namespace Codewise.Model.ArchitectureModel;

/// <summary>
/// The result of binding parsed placeholder values to their declared shapes. Contains only
/// domain values and validation messages; representation and storage stay in the application.
/// </summary>
public sealed record PlaceholderBinding(
    IReadOnlyDictionary<string, object?> Values,
    IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

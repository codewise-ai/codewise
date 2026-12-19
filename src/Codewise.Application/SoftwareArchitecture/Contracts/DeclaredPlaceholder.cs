
namespace Codewise.Application.SoftwareArchitecture.Contracts;

/// <summary>A placeholder declaration authored by a caller.</summary>
public sealed record DeclaredPlaceholder(
    string Id,
    string Name,
    string ValueType = "text",
    bool Many = false,
    IReadOnlyList<DeclaredField>? Fields = null);

/// <summary>
/// Translates between the declaration contracts and the domain shape. Parsing the wire value
/// type here keeps the domain free of transport concerns.
/// </summary>
internal static class PlaceholderDeclarationMapper
{
    public static IReadOnlyList<ComponentPlaceholder>? FromDeclarations(
        IReadOnlyList<DeclaredPlaceholder>? placeholders) =>
        placeholders?.Select(FromDeclaration).ToArray();

    public static ComponentPlaceholder FromDeclaration(DeclaredPlaceholder placeholder) =>
        new(
            placeholder.Id,
            placeholder.Name,
            PlaceholderValueKinds.Parse(
                placeholder.ValueType, $"Placeholder '{placeholder.Id}'"),
            placeholder.Many,
            (placeholder.Fields ?? []).Select(FromField).ToArray());

    public static PlaceholderField FromField(DeclaredField field) =>
        new(
            field.Id,
            field.Name,
            PlaceholderValueKinds.Parse(
                field.ValueType, $"Placeholder field '{field.Id}'"),
            field.Required ?? true,
            field.Many,
            (field.Fields ?? []).Select(FromField).ToArray());

    public static DeclaredPlaceholder ToDeclaration(ComponentPlaceholder placeholder)
    {
        return new DeclaredPlaceholder(
            placeholder.Id,
            placeholder.Name,
            placeholder.Kind.ToWireValue(),
            placeholder.Many,
            (placeholder.Fields ?? []).Select(ToDeclaredField).ToArray());
    }

    private static DeclaredField ToDeclaredField(PlaceholderField field) =>
        new(
            field.Id,
            field.Kind.ToWireValue(),
            field.Name,
            field.Required,
            field.Many,
            (field.Fields ?? []).Select(ToDeclaredField).ToArray());
}

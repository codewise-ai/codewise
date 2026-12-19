namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class PlaceholderValueDocument
{
    public string Id { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;

    public PlaceholderValue ToDomain() => new(Id, Sha256);

    public static PlaceholderValueDocument FromDomain(PlaceholderValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new PlaceholderValueDocument
        {
            Id = value.Id,
            Sha256 = value.Sha256
        };
    }
}

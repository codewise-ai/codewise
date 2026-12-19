namespace Codewise.Infrastructure.ArchitectureModel;

public sealed class CapabilitySlotPlaceholderValueDocument
{
    public string Id { get; init; } = string.Empty;
    public string Sha256 { get; init; } = string.Empty;

    public CapabilitySlotPlaceholderValue ToDomain() => new(Id, Sha256);

    public static CapabilitySlotPlaceholderValueDocument FromDomain(
        CapabilitySlotPlaceholderValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new CapabilitySlotPlaceholderValueDocument
        {
            Id = value.Id,
            Sha256 = value.Sha256
        };
    }
}

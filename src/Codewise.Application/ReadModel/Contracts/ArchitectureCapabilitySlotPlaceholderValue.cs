namespace Codewise.Application.ReadModel.Contracts;

public sealed class ArchitectureCapabilitySlotPlaceholderValue(
    string key, string id, string content)
    : ArchitectureModelItem(key, id, null, "CapabilitySlotPlaceholderValue")
{
    public string Content { get; } = content;
}

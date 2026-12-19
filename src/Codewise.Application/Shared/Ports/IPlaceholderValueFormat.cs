
namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Parses and writes the editor/MCP representation of a placeholder value. Storage is owned by
/// <c>IPlaceholderValueStore</c>; this port only translates the value graph to and from the
/// caller-facing text form.
/// </summary>
public interface IPlaceholderValueFormat
{
    bool TryParse(string raw, string path, out object? value, out IReadOnlyList<string> errors);

    string Format(object? value, ComponentPlaceholder placeholder);
}

namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Validates a template without exposing the template engine to the application layer.
/// </summary>
public interface ITemplateValidator
{
    IReadOnlyList<string> Validate(string content);
}

using Scriban;

namespace Codewise.Infrastructure.SoftwareArchitecture;

/// <summary>Adapter that makes Scriban syntax validation available through an application port.</summary>
public sealed class ScribanTemplateValidator : ITemplateValidator
{
    public IReadOnlyList<string> Validate(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var parsed = Template.Parse(content);
        return parsed.HasErrors
            ? parsed.Messages.Select(message => message.Message).ToArray()
            : [];
    }
}

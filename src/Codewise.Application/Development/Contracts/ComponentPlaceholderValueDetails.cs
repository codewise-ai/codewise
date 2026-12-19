
namespace Codewise.Application.Development.Contracts;

public sealed record ComponentPlaceholderValueDetails(string Id, string Sha256);

internal static class ComponentPlaceholderValueDetailsMapper
{
    public static ComponentPlaceholderValueDetails From(PlaceholderValue value) =>
        new(value.Id, value.Sha256);
}

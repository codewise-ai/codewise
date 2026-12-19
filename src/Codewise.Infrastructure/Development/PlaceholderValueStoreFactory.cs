using Codewise.Application.Shared.Ports;

namespace Codewise.Infrastructure.Development;

public sealed class PlaceholderValueStoreFactory : IPlaceholderValueStoreFactory
{
    public IPlaceholderValueStore Create(string specificationsDirectory, string dataDirectory) =>
        new PlaceholderValueStore(specificationsDirectory, dataDirectory);
}

using System.Security.Cryptography;
using System.Text;
namespace Codewise.Infrastructure.Shared;

/// <summary>Adapter that keeps cryptographic hashing out of the application and domain layers.</summary>
public sealed class Sha256ContentHash : IContentHash
{
    public string ComputeSha256(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }
}

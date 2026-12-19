namespace Codewise.Application.Shared.Ports;

/// <summary>
/// Computes an opaque content fingerprint. Hashing is an infrastructure concern, so the
/// application layer only sees the resulting stable string.
/// </summary>
public interface IContentHash
{
    string ComputeSha256(string content);
}

namespace Codewise.Application.Shared.Contracts;

/// <summary>
/// The shared write payload of every specification and template asset: the content plus the
/// optimistic-concurrency hash expected on the stored version (null creates the asset).
/// </summary>
public sealed record SpecificationUpdate(string Content, string? ExpectedSha256);

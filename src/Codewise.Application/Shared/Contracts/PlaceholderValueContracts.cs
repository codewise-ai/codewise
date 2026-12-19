namespace Codewise.Application.Shared.Contracts;

/// <summary>A stored placeholder value: the value graph and its content hash.</summary>
public sealed record PlaceholderValueAsset(object? Value, string Sha256);

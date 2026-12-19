namespace Codewise.Application.SoftwareArchitecture.Contracts;

/// <summary>A placeholder field declaration authored by a caller.</summary>
public sealed record DeclaredField(
    string Id,
    string ValueType,
    string? Name = null,
    bool? Required = true,
    bool Many = false,
    IReadOnlyList<DeclaredField>? Fields = null);

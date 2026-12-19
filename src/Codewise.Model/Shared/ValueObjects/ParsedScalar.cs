namespace Codewise.Model.Shared;

/// <summary>
/// A scalar parsed from a stored value before it is validated against a placeholder shape.
/// Parsing keeps the YAML syntax information, so the model can distinguish a plain number
/// from the quoted text "7" without depending on the YAML parser.
/// </summary>
public sealed record ParsedScalar(string Value, bool IsPlain, bool IsNull);

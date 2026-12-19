namespace Codewise.Application.Shared.Contracts;

/// <summary>
/// The non-generic view of an application result, letting API edges intercept and translate
/// results without knowing their value type.
/// </summary>
public interface IApplicationResult
{
    bool IsSuccess { get; }

    /// <summary>The untyped success value; null is interpreted by the outcome kind.</summary>
    object? Value { get; }

    ApplicationError? Error { get; }
}

/// <summary>An application result with a strongly typed success value.</summary>
public interface IApplicationResult<out T> : IApplicationResult
{
    new T? Value { get; }
}

namespace Codewise.Application.Shared.Contracts;

/// <summary>
/// A use case result: either the value or one application error. The implicit conversions
/// let use cases return the value or the error directly, so happy paths stay unwrapped.
/// </summary>
public sealed class ApplicationResult<T> : IApplicationResult<T>
{
    private ApplicationResult(T? value, ApplicationError? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public ApplicationError? Error { get; }
    public bool IsSuccess => Error is null;

    object? IApplicationResult.Value => Value;

    public static implicit operator ApplicationResult<T>(T value) => new(value, null);
    public static implicit operator ApplicationResult<T>(ApplicationError error) => new(default, error);

    /// <summary>
    /// Wraps a value that may be null (an "empty outcome", not a failure). A bare
    /// <c>return null;</c> is ambiguous between the value and error conversions, so use this.
    /// </summary>
    public static ApplicationResult<T> Ok(T? value) => new(value, null);

    public TResult Match<TResult>(
        Func<T?, TResult> onSuccess,
        Func<ApplicationError, TResult> onFailure) =>
        IsSuccess ? onSuccess(Value) : onFailure(Error!);
}

/// <summary>The outcome of a use case that produces no value: success, or one application error.</summary>
public sealed class ApplicationResult : IApplicationResult
{
    public static readonly ApplicationResult Ok = new(null);

    private ApplicationResult(ApplicationError? error) => Error = error;

    public ApplicationError? Error { get; }
    public bool IsSuccess => Error is null;
    object? IApplicationResult.Value => null;

    public static implicit operator ApplicationResult(ApplicationError error) => new(error);

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<ApplicationError, TResult> onFailure) =>
        IsSuccess ? onSuccess() : onFailure(Error!);
}

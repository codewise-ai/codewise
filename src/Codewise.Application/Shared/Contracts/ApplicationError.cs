namespace Codewise.Application.Shared.Contracts;

/// <summary>
/// An application-level failure: the input or rule that failed (subject), why (message), and
/// optional rendering data (parameters). Use cases return it inside <see cref="ApplicationResult{T}"/>
/// instead of throwing expected failures.
/// </summary>
public class ApplicationError
{
    public ApplicationError(string subject, string message, dynamic? parameters = null)
    {
        Subject = subject;
        Message = message;
        Parameters = parameters;
    }

    public string Subject { get; set; }
    public string Message { get; set; }
    public dynamic? Parameters { get; set; }
}

namespace Vetality.Web.Services;

// What kind of failure happened (D51). The service says WHAT went wrong;
// each caller decides HOW to show it:
//   Validation → MVC: form error · API: 400
//   NotFound   → MVC/API: 404 (also used for other users' records, D14)
//   Conflict   → MVC: form error · API: 409 (e.g. overlapping appointment, F12)
public enum ServiceErrorType
{
    Validation,
    NotFound,
    Conflict
}

// Result of a service operation that returns no value (delete, approve, cancel ...).
// Services return this instead of throwing exceptions (CLAUDE.md).
// Created only through Success() / Failure(): an inconsistent object
// (e.g. "succeeded" with errors) cannot be built. Read-only after creation.
public class ServiceResult
{
    // protected (not private) so that ServiceResult<T> can call it; nobody else can.
    protected ServiceResult(bool succeeded, ServiceErrorType? errorType, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        ErrorType = errorType;
        Errors = errors;
    }

    public bool Succeeded { get; }

    // null when Succeeded is true.
    public ServiceErrorType? ErrorType { get; }

    // Turkish messages, safe to show to the user (no technical details).
    public IReadOnlyList<string> Errors { get; }

    public static ServiceResult Success() => new(true, null, []);

    public static ServiceResult Failure(ServiceErrorType errorType, params string[] errors) =>
        new(false, errorType, errors);
}

// Result of an operation that also returns a value on success (e.g. the created record).
public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool succeeded, T? value, ServiceErrorType? errorType, IReadOnlyList<string> errors)
        : base(succeeded, errorType, errors)
    {
        Value = value;
    }

    // Filled only when Succeeded is true.
    public T? Value { get; }

    public static ServiceResult<T> Success(T value) => new(true, value, null, []);

    // "new" hides the base Failure so that callers get ServiceResult<T>, not ServiceResult.
    public static new ServiceResult<T> Failure(ServiceErrorType errorType, params string[] errors) =>
        new(false, default, errorType, errors);
}

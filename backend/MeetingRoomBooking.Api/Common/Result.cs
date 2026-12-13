namespace MeetingRoomBooking.Api.Common;

public class Result
{
    public bool IsSuccess => ErrorType == ErrorType.None;
    public ErrorType ErrorType { get; }
    public string? ErrorMessage { get; }

    protected Result(ErrorType errorType, string? errorMessage)
    {
        ErrorType = errorType;
        ErrorMessage = errorMessage;
    }

    public static Result Success() => new(ErrorType.None, null);
    public static Result Validation(string message) => new(ErrorType.Validation, message);
    public static Result Conflict(string message) => new(ErrorType.Conflict, message);
    public static Result NotFound(string message) => new(ErrorType.NotFound, message);
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    private Result(T value) : base(ErrorType.None, null)
    {
        Value = value;
    }

    private Result(ErrorType errorType, string errorMessage) : base(errorType, errorMessage)
    {
    }

    public static Result<T> Success(T value) => new(value);
    public new static Result<T> Validation(string message) => new(ErrorType.Validation, message);
    public new static Result<T> Conflict(string message) => new(ErrorType.Conflict, message);
    public new static Result<T> NotFound(string message) => new(ErrorType.NotFound, message);
}

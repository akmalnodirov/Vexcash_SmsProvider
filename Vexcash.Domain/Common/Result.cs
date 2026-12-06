namespace Vexcash.Domain.Common;

public sealed class Result<T>
{
    public bool IsSuccess { get; }

    public T? Value { get; }

    public string? ErrorCode { get; }

    private Result(bool isSuccess, T? value, string? errorCode)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
    }

    public static Result<T> Success(T value)
    {
        return new Result<T>(true, value, null);
    }

    public static Result<T> Failure(string ErrorCode)
    {
        return new Result<T>(false, default, ErrorCode);
    }
}

public sealed class Result
{
    public string? ErrorCode { get; }
    public bool IsSuccess => ErrorCode is null;

    private Result(string? errorCode)
    {
        ErrorCode = errorCode;
    }

    public static Result Success() => new(null);

    public static Result Failure(string errorCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);
        return new Result(errorCode);
    }
}

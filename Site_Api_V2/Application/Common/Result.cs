namespace Site_Api_V2.Application.Common;

/// <summary>Lightweight operation outcome wrapper for application services.</summary>
public sealed record Result
{
    public bool IsSuccess { get; }
    public ApiError? Error { get; }

    private Result(bool isSuccess, ApiError? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, null);
    public static Result Failure(ApiError error) => new(false, error);
}

/// <summary>Lightweight typed operation outcome wrapper for application services.</summary>
/// <typeparam name="T">Value returned on success.</typeparam>
public sealed record Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public ApiError? Error { get; }

    private Result(bool isSuccess, T? value, ApiError? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);
    public static Result<T> Failure(ApiError error) => new(false, default, error);
}

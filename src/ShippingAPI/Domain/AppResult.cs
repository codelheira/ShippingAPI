namespace ShippingAPI.Domain;

public record AppError(string Code, string Message);

public class AppResult<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public AppError? Error { get; }

    private AppResult(bool isSuccess, T? value, AppError? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static AppResult<T> Success(T value) => new(true, value, null);

    public static AppResult<T> NotFound(string message) =>
        new(false, default, new AppError("NOT_FOUND", message));

    public static AppResult<T> Conflict(string message) =>
        new(false, default, new AppError("CONFLICT", message));

    public static AppResult<T> ValidationError(string message) =>
        new(false, default, new AppError("VALIDATION_ERROR", message));

    public static AppResult<T> Failure(string code, string message) =>
        new(false, default, new AppError(code, message));

    public static implicit operator AppResult<T>(T value) => Success(value);
}

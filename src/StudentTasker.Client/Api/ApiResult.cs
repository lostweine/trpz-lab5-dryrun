namespace StudentTasker.Client.Api;

/// <summary>Помилка, яку повернув сервер. Якщо тіло не є JSON-помилкою, у RawBody лежить сирий текст.</summary>
public sealed record ApiError(bool IsStructured, string? Code, string? Message, string RawBody);

/// <summary>Результат виклику сервера: або значення, або помилка. Меню не працює з HttpResponseMessage.</summary>
public sealed record ApiResult<T>(bool IsSuccess, int StatusCode, T? Value, ApiError? Error)
{
    public static ApiResult<T> Ok(int statusCode, T? value) => new(true, statusCode, value, null);

    public static ApiResult<T> Fail(int statusCode, ApiError error) => new(false, statusCode, default, error);
}

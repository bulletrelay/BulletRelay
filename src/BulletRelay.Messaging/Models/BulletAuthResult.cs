namespace BulletRelay.Messaging.Models;

/// <summary>Result of authentication with login (phone) and password.<para>Результат операции аутентификации по логину (телефону) и паролю.</para></summary>
public sealed class BulletAuthResult
{
    public bool IsSuccess { get; init; }

    /// <summary>JWT (Bearer) token returned by the server on success.<para>JWT (Bearer) токен, полученный от сервера в случае успеха.</para></summary>
    public string? AccessToken { get; init; }

    public string? ErrorMessage { get; init; }

    public static BulletAuthResult Success(string accessToken) => new() { IsSuccess = true, AccessToken = accessToken };

    public static BulletAuthResult Failure(string errorMessage) => new() { IsSuccess = false, ErrorMessage = errorMessage };
}

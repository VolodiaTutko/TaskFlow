namespace TaskFlow.Application.DTOs.Auth;

public enum AuthError
{
    None,
    InvalidCredentials,
    EmailAlreadyExists,
    ValidationFailed,
    LockedOut,
    InvalidRefreshToken
}

public sealed record AuthResult(
    bool Succeeded,
    AuthError Error,
    IReadOnlyList<string> Messages,
    AccessToken? Token = null,
    string? RefreshToken = null)
{
    public static AuthResult Success(
        AccessToken? token = null, string? refreshToken = null) =>
        new(true, AuthError.None, [], token, refreshToken);

    public static AuthResult Failure(
        AuthError error, params string[] messages) =>
        new(false, error, messages);
}
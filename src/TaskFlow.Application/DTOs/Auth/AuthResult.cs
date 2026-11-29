namespace TaskFlow.Application.DTOs.Auth;

public enum AuthError
{
    None,
    InvalidCredentials,
    EmailAlreadyExists,
    ValidationFailed,
    LockedOut
}


public sealed record AuthResult(
    bool Succeeded,
    AuthError Error,
    IReadOnlyList<string> Messages,
    AccessToken? Token = null)
{
    public static AuthResult Success(AccessToken? token = null) =>
        new(true, AuthError.None, [], token);

    public static AuthResult Failure(
        AuthError error, params string[] messages) =>
        new(false, error, messages);
}
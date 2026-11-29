namespace TaskFlow.Application.DTOs.Auth;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
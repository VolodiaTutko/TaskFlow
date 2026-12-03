namespace TaskFlow.Infrastructure.Identity;

public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    // SHA-256 hash (hex, 64 chars). The raw token is never stored.
    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    // Set during rotation: hash of the token that replaced this one.
    public string? ReplacedByTokenHash { get; set; }
}
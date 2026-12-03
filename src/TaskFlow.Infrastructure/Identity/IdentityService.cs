using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Abstractions.Authentification;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Infrastructure.Authentication;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Infrastructure.Identity;
internal sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    TaskFlowDbContext dbContext,
    JwtOptions jwtOptions,
    TimeProvider timeProvider) : IIdentityService
{
    public async Task<AuthResult> RegisterAsync(
        RegisterRequest request, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (result.Succeeded)
        {
            return AuthResult.Success();
        }

        if (result.Errors.Any(e =>
                e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                       or nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            return AuthResult.Failure(
                AuthError.EmailAlreadyExists,
                "A user with this email already exists.");
        }

        return AuthResult.Failure(
            AuthError.ValidationFailed,
            result.Errors.Select(e => e.Description).ToArray());
    }

    public async Task<AuthResult> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            return InvalidCredentials();
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return AuthResult.Failure(
                AuthError.LockedOut,
                "Account is temporarily locked. Try again later.");
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            return InvalidCredentials();
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var token = tokenService.CreateAccessToken(
            user.Id, user.Email ?? request.Email);

        var refreshToken = await IssueRefreshTokenAsync(user.Id, cancellationToken);

        return AuthResult.Success(token, refreshToken);
    }

    public async Task<AuthResult> RefreshAsync(
    string refreshToken, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var hash = RefreshTokenGenerator.Hash(refreshToken);

        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (stored is null || stored.ExpiresAt <= now)
        {
            return InvalidRefreshToken();
        }

        if (stored.RevokedAt is not null)
        {
            // An already used token came back: assume it was stolen
            // and end every session of this user.
            await RevokeAllForUserAsync(stored.UserId, now, cancellationToken);
            return InvalidRefreshToken();
        }

        var user = await userManager.FindByIdAsync(stored.UserId.ToString());
        if (user is null)
        {
            return InvalidRefreshToken();
        }

        var (newToken, newRawToken) = CreateRefreshToken(user.Id, now);

        stored.RevokedAt = now;
        stored.ReplacedByTokenHash = newToken.TokenHash;

        await dbContext.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.CreateAccessToken(
            user.Id, user.Email ?? string.Empty);

        return AuthResult.Success(accessToken, newRawToken);
    }

    public async Task LogoutAsync(
    string refreshToken, CancellationToken cancellationToken)
    {
        var hash = RefreshTokenGenerator.Hash(refreshToken);

        var stored = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(
                t => t.TokenHash == hash && t.RevokedAt == null,
                cancellationToken);

        if (stored is null)
        {
            return;
        }

        stored.RevokedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static AuthResult InvalidCredentials() =>
        AuthResult.Failure(
            AuthError.InvalidCredentials,
            "Invalid email or password.");

    private async Task<string> IssueRefreshTokenAsync(
    Guid userId, CancellationToken cancellationToken)
    {
        var (_, rawToken) = CreateRefreshToken(userId, timeProvider.GetUtcNow());

        await dbContext.SaveChangesAsync(cancellationToken);

        return rawToken;
    }

    private (RefreshToken Entity, string RawToken) CreateRefreshToken(
        Guid userId, DateTimeOffset now)
    {
        var rawToken = RefreshTokenGenerator.Generate();

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = RefreshTokenGenerator.Hash(rawToken),
            CreatedAt = now,
            ExpiresAt = now.AddDays(jwtOptions.RefreshTokenDays)
        };

        dbContext.RefreshTokens.Add(entity);

        return (entity, rawToken);
    }

    private Task<int> RevokeAllForUserAsync(
    Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
    dbContext.RefreshTokens
        .Where(t => t.UserId == userId && t.RevokedAt == null)
        .ExecuteUpdateAsync(
            s => s.SetProperty(t => t.RevokedAt, (DateTimeOffset?)now),
            cancellationToken);

    private static AuthResult InvalidRefreshToken() =>
        AuthResult.Failure(
            AuthError.InvalidRefreshToken,
            "Invalid refresh token.");

}
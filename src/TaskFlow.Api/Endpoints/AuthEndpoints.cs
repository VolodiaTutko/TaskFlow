using TaskFlow.Application.Abstractions.Authentification;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Application.Validation;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace TaskFlow.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            IIdentityService identityService,
            CancellationToken cancellationToken) =>
        {
            var errors = AuthRequestValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await identityService.RegisterAsync(
                request, cancellationToken);

            return result.Succeeded
                ? Results.StatusCode(StatusCodes.Status201Created)
                : ToProblem(result);
        });

        group.MapPost("/login", async (
            LoginRequest request,
            IIdentityService identityService,
            CancellationToken cancellationToken) =>
        {
            var errors = AuthRequestValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await identityService.LoginAsync(
                request, cancellationToken);

            if (!result.Succeeded)
            {
                return ToProblem(result);
            }

            return Results.Ok(ToLoginResponse(result));
        });

        group.MapGet("/me", (ClaimsPrincipal user) =>
        {
            var sub = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var email = user.FindFirstValue(JwtRegisteredClaimNames.Email);

            return Guid.TryParse(sub, out var id) && email is not null
                ? Results.Ok(new CurrentUserResponse(id, email))
                : Results.Unauthorized();
        }).RequireAuthorization();

        group.MapPost("/refresh", async (
            RefreshTokenRequest request,
            IIdentityService identityService,
            CancellationToken cancellationToken) =>
        {
            var errors = AuthRequestValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            var result = await identityService.RefreshAsync(
                request.RefreshToken, cancellationToken);

            return result.Succeeded
                ? Results.Ok(ToLoginResponse(result))
                : ToProblem(result);
        });

        group.MapPost("/logout", async (
            RefreshTokenRequest request,
            IIdentityService identityService,
            CancellationToken cancellationToken) =>
        {
            var errors = AuthRequestValidator.Validate(request);
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            await identityService.LogoutAsync(
                request.RefreshToken, cancellationToken);

            return Results.NoContent();
        });

        return app;
    }



    private static IResult ToProblem(AuthResult result) => result.Error switch
    {
        AuthError.EmailAlreadyExists => Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Conflict",
            detail: result.Messages.FirstOrDefault()),

        AuthError.InvalidCredentials => Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized",
            detail: result.Messages.FirstOrDefault()),

        AuthError.InvalidRefreshToken => Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized",
            detail: result.Messages.FirstOrDefault()),

        AuthError.LockedOut => Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Too Many Requests",
            detail: result.Messages.FirstOrDefault()),

        AuthError.ValidationFailed => Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                ["password"] = result.Messages.ToArray()
            }),

        _ => Results.Problem()
    };

    private static LoginResponse ToLoginResponse(AuthResult result)
    {
        var token = result.Token ?? throw new InvalidOperationException(
            "Authentication succeeded without an access token.");

        var refreshToken = result.RefreshToken ?? throw new InvalidOperationException(
            "Authentication succeeded without a refresh token.");

        return new LoginResponse(token.Value, token.ExpiresAt, refreshToken);
    }
}
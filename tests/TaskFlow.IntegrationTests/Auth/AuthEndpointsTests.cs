using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskFlow.Application.Abstractions.Authentification;
using TaskFlow.Application.DTOs.Auth;

namespace TaskFlow.IntegrationTests.Auth;

public sealed class AuthEndpointsTests
{
    private static readonly object ValidRegister =
        new { email = "user@example.com", password = "Test1234", displayName = "User" };

    private static readonly object ValidLogin =
        new { email = "user@example.com", password = "Test1234" };

    [Fact]
    public async Task Register_ShouldReturn201_WhenSucceeded()
    {
        var response = await PostAsync(
            "/api/auth/register", ValidRegister, AuthResult.Success());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Register_ShouldReturn409_WhenEmailExists()
    {
        var response = await PostAsync(
            "/api/auth/register", ValidRegister,
            AuthResult.Failure(AuthError.EmailAlreadyExists, "exists"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_ShouldReturn400_WhenPasswordRejectedByIdentity()
    {
        var response = await PostAsync(
            "/api/auth/register", ValidRegister,
            AuthResult.Failure(AuthError.ValidationFailed, "Password too short."));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Register_ShouldReturn400_WhenEmailIsInvalid_BeforeCallingService()
    {
        // The fake would return success, so 400 proves the validator ran first.
        var response = await PostAsync(
            "/api/auth/register",
            new { email = "not-an-email", password = "Test1234" },
            AuthResult.Success());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldReturn200WithToken_WhenSucceeded()
    {
        var token = new AccessToken("test-token", DateTimeOffset.UtcNow.AddMinutes(15));

        var response = await PostAsync(
           "/api/auth/login", ValidLogin,
           AuthResult.Success(token, "test-refresh-token"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal("test-token", body?.AccessToken);
        Assert.Equal("test-refresh-token", body?.RefreshToken);
    }

    [Fact]
    public async Task Login_ShouldReturn401_WhenCredentialsAreInvalid()
    {
        var response = await PostAsync(
            "/api/auth/login", ValidLogin,
            AuthResult.Failure(AuthError.InvalidCredentials, "invalid"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldReturn429_WhenAccountIsLockedOut()
    {
        var response = await PostAsync(
            "/api/auth/login", ValidLogin,
            AuthResult.Failure(AuthError.LockedOut, "locked"));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldReturn400_WhenPasswordIsEmpty()
    {
        var response = await PostAsync(
            "/api/auth/login",
            new { email = "user@example.com", password = "" },
            AuthResult.Success());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_ShouldReturn200WithNewTokens_WhenSucceeded()
    {
        var token = new AccessToken(
            "new-access-token", DateTimeOffset.UtcNow.AddMinutes(15));

        var response = await PostAsync(
            "/api/auth/refresh",
            new { refreshToken = "old-refresh-token" },
            AuthResult.Success(token, "new-refresh-token"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal("new-access-token", body?.AccessToken);
        Assert.Equal("new-refresh-token", body?.RefreshToken);
    }

    [Fact]
    public async Task Refresh_ShouldReturn401_WhenRefreshTokenIsInvalid()
    {
        var response = await PostAsync(
            "/api/auth/refresh",
            new { refreshToken = "bad-token" },
            AuthResult.Failure(AuthError.InvalidRefreshToken, "invalid"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_ShouldReturn400_WhenRefreshTokenIsEmpty_BeforeCallingService()
    {
        // The fake would return success, so 400 proves the validator ran first.
        var response = await PostAsync(
            "/api/auth/refresh",
            new { refreshToken = "" },
            AuthResult.Success());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldReturn204_WhenRefreshTokenIsProvided()
    {
        var response = await PostAsync(
            "/api/auth/logout",
            new { refreshToken = "some-token" },
            AuthResult.Success());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldReturn400_WhenRefreshTokenIsEmpty()
    {
        var response = await PostAsync(
            "/api/auth/logout",
            new { refreshToken = "" },
            AuthResult.Success());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> PostAsync(
        string url, object body, AuthResult serviceResult)
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IIdentityService>();
                    services.AddScoped<IIdentityService>(
                        _ => new FakeIdentityService(serviceResult));
                });
            });

        using var client = factory.CreateClient();
        return await client.PostAsJsonAsync(url, body);
    }

    private sealed class FakeIdentityService(AuthResult result) : IIdentityService
    {
        public Task<AuthResult> RegisterAsync(
            RegisterRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(result);

        public Task<AuthResult> LoginAsync(
            LoginRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(result);

        public Task<AuthResult> RefreshAsync(
           string refreshToken, CancellationToken cancellationToken) =>
           Task.FromResult(result);

        public Task LogoutAsync(
           string refreshToken, CancellationToken cancellationToken) =>
           Task.CompletedTask;
    }
}
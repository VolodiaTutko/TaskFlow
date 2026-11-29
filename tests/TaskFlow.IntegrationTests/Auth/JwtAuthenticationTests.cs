using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Application.Abstractions.Authentification;
using TaskFlow.Application.DTOs.Auth;
using TaskFlow.Infrastructure.Authentication;

namespace TaskFlow.IntegrationTests.Auth;

public sealed class JwtAuthenticationTests
{
    [Fact]
    public async Task Me_ShouldReturn401_WhenTokenIsMissing()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ShouldReturnUser_WhenTokenIsValid()
    {
        using var factory = new WebApplicationFactory<Program>();
        var userId = Guid.NewGuid();
        var token = factory.Services.GetRequiredService<ITokenService>()
            .CreateAccessToken(userId, "user@example.com");

        using var client = CreateClient(factory, token.Value);
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        Assert.Equal(new CurrentUserResponse(userId, "user@example.com"), body);
    }

    [Fact]
    public async Task Me_ShouldReturn401_WhenTokenIsTampered()
    {
        using var factory = new WebApplicationFactory<Program>();
        var token = factory.Services.GetRequiredService<ITokenService>()
            .CreateAccessToken(Guid.NewGuid(), "user@example.com");

        using var client = CreateClient(factory, token.Value + "x");
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ShouldReturn401_WhenTokenIsExpired()
    {
        var anHourAgo = DateTimeOffset.UtcNow.AddHours(-1);

        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<TimeProvider>();
                    services.AddSingleton<TimeProvider>(new FixedTimeProvider(anHourAgo));
                });
            });

        var token = factory.Services.GetRequiredService<ITokenService>()
            .CreateAccessToken(Guid.NewGuid(), "user@example.com");

        using var client = CreateClient(factory, token.Value);
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_ShouldReturn401_WhenSignedWithDifferentKey()
    {
        using var factory = new WebApplicationFactory<Program>();
        var options = factory.Services.GetRequiredService<JwtOptions>();

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, "user@example.com")
            ]),
            Issuer = options.Issuer,
            Audience = options.Audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes("a-completely-different-key-0123456789!!")),
                SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        using var client = CreateClient(factory, token);
        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpClient CreateClient(
        WebApplicationFactory<Program> factory, string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
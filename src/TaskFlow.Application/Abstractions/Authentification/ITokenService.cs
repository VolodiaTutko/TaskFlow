using TaskFlow.Application.DTOs.Auth;

namespace TaskFlow.Application.Abstractions.Authentification;

public interface ITokenService
{
    AccessToken CreateAccessToken(Guid userId, string email);
}
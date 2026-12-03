using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace TaskFlow.Infrastructure.Authentication;

internal static class RefreshTokenGenerator
{
    private const int TokenSizeInBytes = 32;

    public static string Generate() =>
        Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenSizeInBytes));

    public static string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
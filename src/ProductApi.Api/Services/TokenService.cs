using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace ProductApi.Api.Services;

public interface ITokenService
{
    AuthResponse IssueToken(string userName, string role);
    AuthResponse Refresh(string refreshToken);
}

public sealed record RegisterRequest(string UserName, string Password, string? Role);

public sealed record LoginRequest(string UserName, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public sealed class TokenService : ITokenService
{
    private readonly IConfiguration _configuration;
    private static readonly Dictionary<string, (string UserName, string Role, DateTime ExpiresAt)> RefreshTokens = new();

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public AuthResponse IssueToken(string userName, string role)
    {
        var jwt = _configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["SigningKey"]!));
        var expiresAt = DateTime.UtcNow.AddMinutes(jwt.GetValue<int>("AccessTokenMinutes"));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userName),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Role, role)
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        RefreshTokens[refreshToken] = (userName, role, DateTime.UtcNow.AddDays(jwt.GetValue<int>("RefreshTokenDays")));

        return new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), refreshToken, expiresAt);
    }

    public AuthResponse Refresh(string refreshToken)
    {
        if (!RefreshTokens.TryGetValue(refreshToken, out var stored) || stored.ExpiresAt <= DateTime.UtcNow)
        {
            throw new UnauthorizedAccessException("Refresh token is invalid or expired.");
        }

        RefreshTokens.Remove(refreshToken);
        return IssueToken(stored.UserName, stored.Role);
    }
}

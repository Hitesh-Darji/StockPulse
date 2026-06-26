using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WarehouseHub.Application.Abstractions;

namespace WarehouseHub.Infrastructure.Security;

/// <summary>
/// JWT token service implementation.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public string CreateAccessToken(int userId, string userName, IReadOnlyCollection<string> permissions, bool rememberMe, int tokenVersion)
    {
        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, userName),
            new("tv", tokenVersion.ToString())
        ];

        claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));

        SymmetricSecurityKey key = new(Encoding.UTF8.GetBytes(_options.SecretKey));
        SigningCredentials credentials = new(key, SecurityAlgorithms.HmacSha256);
        DateTime expires = rememberMe
            ? DateTime.UtcNow.AddDays(_options.AccessTokenRememberMeDays)
            : DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

        JwtSecurityToken token = new(
            _options.Issuer,
            _options.Audience,
            claims,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

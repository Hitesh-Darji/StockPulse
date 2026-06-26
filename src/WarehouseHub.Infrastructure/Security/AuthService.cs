using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WarehouseHub.Application.Abstractions;
using WarehouseHub.Application.Authentication;
using WarehouseHub.Application.Security;
using WarehouseHub.Domain.Entities;
using WarehouseHub.Infrastructure.Persistence;
using WarehouseHub.Infrastructure.Security;

namespace WarehouseHub.Infrastructure.Security;

/// <summary>
/// Authentication operations: login, tokens, lockout, password lifecycle.
/// </summary>
public sealed class AuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly WarehouseHubDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        WarehouseHubDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IPasswordHasher passwordHasher,
        IOptions<JwtOptions> jwtOptions,
        ILogger<AuthService> logger)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _passwordHasher = passwordHasher;
        _jwtOptions = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.UserName == request.UserName, cancellationToken);

        if (user is null)
        {
            await RecordLoginAsync(null, request.UserName, false, client, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return AuthResult.Fail("Invalid credentials.");
        }

        if (!user.IsActive)
        {
            await RecordLoginAsync(user, user.UserName, false, client, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return AuthResult.Fail("Account is deactivated.");
        }

        if (user.IsLocked || (user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.UtcNow))
        {
            await RecordLoginAsync(user, user.UserName, false, client, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return AuthResult.Fail("Account is locked. Contact an administrator.");
        }

        if (user.LockoutEnd.HasValue && user.LockoutEnd <= DateTime.UtcNow)
        {
            user.LockoutEnd = null;
            user.FailedLoginAttempts = 0;
            user.IsLocked = false;
        }

        bool passwordValid = _passwordHasher.VerifyPassword(request.Password, user.PasswordHash);
        if (!passwordValid && user.PasswordHash == request.Password)
        {
            passwordValid = true;
            user.PasswordHash = _passwordHasher.HashPassword(request.Password);
            user.PasswordChangedAt = DateTime.UtcNow;
        }

        if (!passwordValid)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.IsLocked = true;
                user.LockoutEnd = DateTime.UtcNow.Add(LockoutDuration);
                _logger.LogWarning("User {UserName} locked after failed login attempts.", user.UserName);
            }

            await RecordLoginAsync(user, user.UserName, false, client, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return AuthResult.Fail("Invalid credentials.");
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.IsLocked = false;
        user.LastLoginAt = DateTime.UtcNow;

        var permissions = await GetUserPermissionsAsync(user.Id, cancellationToken);
        string accessToken = _jwtTokenService.CreateAccessToken(user.Id, user.UserName, permissions, request.RememberMe, user.TokenVersion);
        RefreshToken refreshToken = await CreateRefreshTokenAsync(user.Id, request.RememberMe, client, cancellationToken);

        await RecordLoginAsync(user, user.UserName, true, client, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        int expiryDays = await GetPasswordExpiryDaysAsync(cancellationToken);
        bool passwordExpired = user.PasswordChangedAt.HasValue
            && user.PasswordChangedAt.Value.AddDays(expiryDays) < DateTime.UtcNow;

        return AuthResult.Ok(accessToken, refreshToken.Token, passwordExpired);
    }

    public async Task<AuthResult> RefreshAsync(string refreshTokenValue, ClientInfo client, CancellationToken cancellationToken)
    {
        RefreshToken? token = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(x => x.Token == refreshTokenValue, cancellationToken);

        if (token is null || !token.IsActive)
        {
            return AuthResult.Fail("Invalid or expired refresh token.");
        }

        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == token.UserId, cancellationToken);
        if (user is null || !user.IsActive || user.IsLocked)
        {
            return AuthResult.Fail("User account is not available.");
        }

        token.RevokedAt = DateTime.UtcNow;
        RefreshToken newRefresh = await CreateRefreshTokenAsync(user.Id, token.RememberMe, client, cancellationToken);
        token.ReplacedByToken = newRefresh.Token;

        var permissions = await GetUserPermissionsAsync(user.Id, cancellationToken);
        string accessToken = _jwtTokenService.CreateAccessToken(user.Id, user.UserName, permissions, token.RememberMe, user.TokenVersion);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return AuthResult.Ok(accessToken, newRefresh.Token, false);
    }

    public async Task LogoutAsync(int userId, string refreshTokenValue, CancellationToken cancellationToken)
    {
        RefreshToken? token = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Token == refreshTokenValue && x.RevokedAt == null, cancellationToken);
        if (token is not null)
        {
            token.RevokedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("User {UserId} logged out.", userId);
    }

    public async Task LogoutAllAsync(int userId, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is not null)
        {
            user.TokenVersion++;
            user.UpdatedDate = DateTime.UtcNow;
        }

        var tokens = await _dbContext.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (RefreshToken token in tokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("All sessions revoked for user {UserId}.", userId);
    }

    public async Task<string?> ForgotPasswordAsync(string emailOrUsername, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users
            .FirstOrDefaultAsync(x => x.Email == emailOrUsername || x.UserName == emailOrUsername, cancellationToken);

        if (user is null)
        {
            return null;
        }

        string token = Guid.NewGuid().ToString("N");
        _dbContext.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = user.Id,
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedByUserId = user.Id
        });
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Password reset requested for {UserName}.", user.UserName);
        return token;
    }

    public async Task<(bool Success, string Message)> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken)
    {
        PasswordResetToken? reset = await _dbContext.PasswordResetTokens
            .FirstOrDefaultAsync(x => x.Token == token && !x.IsUsed && x.ExpiresAt > DateTime.UtcNow, cancellationToken);

        if (reset is null)
        {
            return (false, "Invalid or expired reset token.");
        }

        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == reset.UserId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0)
        {
            return (false, string.Join(' ', errors));
        }

        if (await IsPasswordReusedAsync(user, newPassword, cancellationToken))
        {
            return (false, "Password was used recently. Choose a different password.");
        }

        await SavePasswordHistoryAsync(user, cancellationToken);
        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.PasswordChangedAt = DateTime.UtcNow;
        user.FailedLoginAttempts = 0;
        user.IsLocked = false;
        user.LockoutEnd = null;
        reset.IsUsed = true;

        await LogoutAllAsync(user.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, "Password reset successfully.");
    }

    public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        User? user = await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);
        if (user is null)
        {
            return (false, "User not found.");
        }

        bool currentValid = _passwordHasher.VerifyPassword(currentPassword, user.PasswordHash)
            || user.PasswordHash == currentPassword;

        if (!currentValid)
        {
            return (false, "Current password is incorrect.");
        }

        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0)
        {
            return (false, string.Join(' ', errors));
        }

        if (await IsPasswordReusedAsync(user, newPassword, cancellationToken))
        {
            return (false, "Password was used recently. Choose a different password.");
        }

        await SavePasswordHistoryAsync(user, cancellationToken);
        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.PasswordChangedAt = DateTime.UtcNow;
        user.UpdatedDate = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (true, "Password changed successfully.");
    }

    public async Task SetPasswordAsync(User user, string newPassword, CancellationToken cancellationToken)
    {
        var errors = PasswordPolicy.Validate(newPassword);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(' ', errors));
        }

        await SavePasswordHistoryAsync(user, cancellationToken);
        user.PasswordHash = _passwordHasher.HashPassword(newPassword);
        user.PasswordChangedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<object>> GetSessionsAsync(int userId, CancellationToken cancellationToken) =>
        await _dbContext.RefreshTokens.AsNoTracking()
            .Where(x => x.UserId == userId && x.RevokedAt == null && x.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(x => x.CreatedDate)
            .Select(x => (object)new
            {
                x.PublicId,
                x.CreatedDate,
                x.ExpiresAt,
                x.IpAddress,
                x.Browser,
                x.Device,
                x.RememberMe
            })
            .ToListAsync(cancellationToken);

    private async Task<List<string>> GetUserPermissionsAsync(int userId, CancellationToken cancellationToken) =>
        await (from ur in _dbContext.UserRoles
               join rp in _dbContext.RolePermissions on ur.RoleId equals rp.RoleId
               join p in _dbContext.Permissions on rp.PermissionId equals p.Id
               where ur.UserId == userId
               select p.Code).Distinct().ToListAsync(cancellationToken);

    private Task<RefreshToken> CreateRefreshTokenAsync(int userId, bool rememberMe, ClientInfo client, CancellationToken cancellationToken)
    {
        int days = rememberMe ? _jwtOptions.RefreshTokenRememberMeDays : _jwtOptions.RefreshTokenDays;
        RefreshToken refresh = new()
        {
            UserId = userId,
            Token = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(days),
            IpAddress = client.IpAddress,
            Browser = client.Browser,
            Device = client.Device,
            RememberMe = rememberMe,
            CreatedByUserId = userId
        };
        _dbContext.RefreshTokens.Add(refresh);
        return Task.FromResult(refresh);
    }

    private async Task RecordLoginAsync(User? user, string userName, bool success, ClientInfo client, CancellationToken cancellationToken)
    {
        _dbContext.LoginHistories.Add(new LoginHistory
        {
            UserId = user?.Id ?? 0,
            UserName = userName,
            IsSuccess = success,
            IpAddress = client.IpAddress,
            Browser = client.Browser,
            Device = client.Device,
            CreatedByUserId = user?.Id
        });
        await Task.CompletedTask;
    }

    private async Task SavePasswordHistoryAsync(User user, CancellationToken cancellationToken)
    {
        _dbContext.PasswordHistories.Add(new PasswordHistory
        {
            UserId = user.Id,
            PasswordHash = user.PasswordHash,
            CreatedByUserId = user.Id
        });

        var old = await _dbContext.PasswordHistories
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedDate)
            .Skip(PasswordPolicy.HistoryCount)
            .ToListAsync(cancellationToken);
        _dbContext.PasswordHistories.RemoveRange(old);
    }

    private async Task<bool> IsPasswordReusedAsync(User user, string newPassword, CancellationToken cancellationToken)
    {
        if (_passwordHasher.VerifyPassword(newPassword, user.PasswordHash))
        {
            return true;
        }

        var history = await _dbContext.PasswordHistories
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedDate)
            .Take(PasswordPolicy.HistoryCount)
            .Select(x => x.PasswordHash)
            .ToListAsync(cancellationToken);

        return history.Any(hash => _passwordHasher.VerifyPassword(newPassword, hash));
    }

    private async Task<int> GetPasswordExpiryDaysAsync(CancellationToken cancellationToken)
    {
        string? value = await _dbContext.AppSettings.AsNoTracking()
            .Where(x => x.Key == "PasswordExpiryDays")
            .Select(x => x.Value)
            .FirstOrDefaultAsync(cancellationToken);
        return int.TryParse(value, out int days) ? days : 90;
    }
}

public sealed record ClientInfo(string IpAddress, string Browser, string Device);

public sealed class AuthResult
{
    public bool Success { get; init; }
    public string Message { get; init; } = string.Empty;
    public string? AccessToken { get; init; }
    public string? RefreshToken { get; init; }
    public bool PasswordExpired { get; init; }

    public static AuthResult Ok(string accessToken, string refreshToken, bool passwordExpired) =>
        new() { Success = true, AccessToken = accessToken, RefreshToken = refreshToken, PasswordExpired = passwordExpired };

    public static AuthResult Fail(string message) =>
        new() { Success = false, Message = message };
}

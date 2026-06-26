using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WarehouseHub.API.Extensions;
using WarehouseHub.Application.Authentication;
using WarehouseHub.Infrastructure.Security;
using WarehouseHub.Shared.Contracts;

namespace WarehouseHub.API.Controllers.v1;

/// <summary>
/// Authentication endpoints.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly IValidator<LoginRequest> _validator;

    public AuthController(AuthService authService, IValidator<LoginRequest> validator)
    {
        _authService = authService;
        _validator = validator;
    }

    [HttpPost("login")]
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return BadRequest(ApiResponse<object>.Fail(
                "Validation failed.",
                HttpContext.TraceIdentifier,
                validationResult.Errors.Select(x => x.ErrorMessage)));
        }

        AuthResult result = await _authService.LoginAsync(request, HttpContext.GetClientInfo(), cancellationToken);
        if (!result.Success)
        {
            return Unauthorized(ApiResponse<object>.Fail(result.Message, HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(
            new { result.AccessToken, result.RefreshToken, result.PasswordExpired },
            result.PasswordExpired ? "Login successful. Password expired — please change it." : "Login successful.",
            HttpContext.TraceIdentifier));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        AuthResult result = await _authService.RefreshAsync(request.RefreshToken, HttpContext.GetClientInfo(), cancellationToken);
        if (!result.Success)
        {
            return Unauthorized(ApiResponse<object>.Fail(result.Message, HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(
            new { result.AccessToken, result.RefreshToken },
            "Token refreshed.",
            HttpContext.TraceIdentifier));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> LogoutAsync([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        await _authService.LogoutAsync(userId.Value, request.RefreshToken, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Logged out.", HttpContext.TraceIdentifier));
    }

    [Authorize]
    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAllAsync(CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        await _authService.LogoutAllAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "All devices logged out.", HttpContext.TraceIdentifier));
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPasswordAsync([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        string? token = await _authService.ForgotPasswordAsync(request.EmailOrUserName, cancellationToken);
        return Ok(ApiResponse<object>.Ok(
            new { ResetToken = token },
            token is null
                ? "If the account exists, a reset link has been sent."
                : "Reset token generated. In production this is sent by email; for demo use the token from the response.",
            HttpContext.TraceIdentifier));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        (bool success, string message) = await _authService.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);
        if (!success)
        {
            return BadRequest(ApiResponse<object>.Fail(message, HttpContext.TraceIdentifier));
        }

        return Ok(ApiResponse<object>.Ok(null, message, HttpContext.TraceIdentifier));
    }

    [Authorize]
    [HttpGet("sessions")]
    public async Task<IActionResult> SessionsAsync(CancellationToken cancellationToken)
    {
        int? userId = User.GetUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<object>.Fail("Invalid user context.", HttpContext.TraceIdentifier));
        }

        var sessions = await _authService.GetSessionsAsync(userId.Value, cancellationToken);
        return Ok(ApiResponse<object>.Ok(sessions, "Active sessions loaded.", HttpContext.TraceIdentifier));
    }
}

public sealed class RefreshTokenRequest
{
    public required string RefreshToken { get; init; }
}

public sealed class ForgotPasswordRequest
{
    public required string EmailOrUserName { get; init; }
}

public sealed class ResetPasswordRequest
{
    public required string Token { get; init; }
    public required string NewPassword { get; init; }
}

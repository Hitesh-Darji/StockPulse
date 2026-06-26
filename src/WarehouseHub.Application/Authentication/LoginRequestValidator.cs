using FluentValidation;

namespace WarehouseHub.Application.Authentication;

/// <summary>
/// Validates login request.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}

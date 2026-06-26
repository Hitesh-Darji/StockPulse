namespace WarehouseHub.Application.Security;

/// <summary>
/// Password complexity and history rules.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int HistoryCount = 5;

    public static IReadOnlyList<string> Validate(string password)
    {
        List<string> errors = [];
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength)
        {
            errors.Add($"Password must be at least {MinLength} characters.");
        }

        if (!password.Any(char.IsUpper))
        {
            errors.Add("Password must contain at least one uppercase letter.");
        }

        if (!password.Any(char.IsLower))
        {
            errors.Add("Password must contain at least one lowercase letter.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add("Password must contain at least one digit.");
        }

        if (!password.Any(ch => !char.IsLetterOrDigit(ch)))
        {
            errors.Add("Password must contain at least one special character.");
        }

        return errors;
    }
}

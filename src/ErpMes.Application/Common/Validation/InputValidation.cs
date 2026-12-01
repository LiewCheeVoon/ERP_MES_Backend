using System.Net.Mail;
using ErpMes.Application.Common.Exceptions;

namespace ErpMes.Application.Common.Validation;

/// <summary>
/// Shared text, email, choice, and currency validation used by the business services.
/// </summary>
public static class InputValidation
{
    public static string RequireText(string? value, string label, int maxLength)
    {
        var cleaned = OptionalText(value, label, maxLength);

        if (cleaned is null)
        {
            throw new ValidationException($"{label} is required.");
        }

        return cleaned;
    }

    public static string? OptionalText(string? value, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            throw new ValidationException($"{label} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? OptionalEmail(string? value, string label)
    {
        var email = OptionalText(value, label, 256);

        if (email is null)
        {
            return null;
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            throw new ValidationException($"{label} is not a valid email address.");
        }

        return email;
    }

    public static string? NormalizeChoice(
        string? value,
        string label,
        IReadOnlyList<string> allowed,
        int maxLength
    )
    {
        var cleaned = OptionalText(value, label, maxLength);

        if (cleaned is null)
        {
            return null;
        }

        foreach (var option in allowed)
        {
            if (string.Equals(option, cleaned, StringComparison.OrdinalIgnoreCase))
            {
                return option;
            }
        }

        throw new ValidationException($"{label} must be one of: {string.Join(", ", allowed)}.");
    }

    public static string NormalizeCurrency(string? value)
    {
        var code = OptionalText(value, "Currency code", 3);

        return code is null ? "MYR" : code.ToUpperInvariant();
    }

    public static decimal RequireNonNegative(decimal value, string label)
    {
        if (value < 0)
        {
            throw new ValidationException($"{label} cannot be negative.");
        }

        if (value > 999_999_999.99m)
        {
            throw new ValidationException($"{label} cannot exceed 999,999,999.99.");
        }

        return value;
    }
}

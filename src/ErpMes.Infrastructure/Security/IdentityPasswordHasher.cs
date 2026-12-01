using ErpMes.Application.Auth;
using ErpMes.Domain.Auth;
using Microsoft.AspNetCore.Identity;

namespace ErpMes.Infrastructure.Security;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<AppUser> _inner = new();

    public string HashPassword(AppUser user, string password) =>
        _inner.HashPassword(user, password);

    public PasswordVerificationOutcome VerifyPassword(
        AppUser user,
        string passwordHash,
        string providedPassword
    )
    {
        return _inner.VerifyHashedPassword(user, passwordHash, providedPassword) switch
        {
            PasswordVerificationResult.Success => PasswordVerificationOutcome.Success,
            PasswordVerificationResult.SuccessRehashNeeded =>
                PasswordVerificationOutcome.SuccessRehashNeeded,
            _ => PasswordVerificationOutcome.Failed,
        };
    }
}

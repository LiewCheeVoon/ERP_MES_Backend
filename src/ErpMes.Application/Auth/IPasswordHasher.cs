using ErpMes.Domain.Auth;

namespace ErpMes.Application.Auth;

public enum PasswordVerificationOutcome
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}

public interface IPasswordHasher
{
    string HashPassword(AppUser user, string password);

    PasswordVerificationOutcome VerifyPassword(
        AppUser user,
        string passwordHash,
        string providedPassword
    );
}

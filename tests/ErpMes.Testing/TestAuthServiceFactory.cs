using ErpMes.Application.Auth;
using ErpMes.Infrastructure.Persistence;
using ErpMes.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace ErpMes.Testing;

public static class TestAuthServiceFactory
{
    public static AuthService Create(ErpMesDbContext context, TimeProvider timeProvider)
    {
        var authOptions = Options.Create(TestOptions.Auth());
        var jwtOptions = Options.Create(TestOptions.Jwt());
        var passwordHasher = new IdentityPasswordHasher();
        var jwtTokenService = new JwtTokenService(jwtOptions, authOptions, timeProvider);

        return new AuthService(
            context,
            passwordHasher,
            jwtTokenService,
            authOptions,
            timeProvider
        );
    }
}

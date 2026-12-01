using ErpMes.Domain.Auth;
using ErpMes.Domain.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Application.Common.Interfaces;

public interface IErpMesDbContext
{
    DbSet<AppUser> Users { get; }
    DbSet<AppRole> Roles { get; }
    DbSet<AppUserRole> UserRoles { get; }
    DbSet<AppUserSession> UserSessions { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    DbSet<ApplicationModule> Applications { get; }
    DbSet<Entitlement> Entitlements { get; }
    DbSet<RoleEntitlement> RoleEntitlements { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

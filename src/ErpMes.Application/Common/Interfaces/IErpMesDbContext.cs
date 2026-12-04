using ErpMes.Domain.Auth;
using ErpMes.Domain.Authorization;
using ErpMes.Domain.Erp.Customers;
using ErpMes.Domain.Erp.MasterCards;
using ErpMes.Domain.Erp.Suppliers;
using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Application.Common.Interfaces;

public interface IErpMesDbContext
{
    DbSet<AppUser> Users { get; }
    DbSet<AppRole> Roles { get; }
    DbSet<AppUserRole> UserRoles { get; }
    DbSet<AppUserSession> UserSessions { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AccessAuditEntry> AccessAuditEntries { get; }

    DbSet<ApplicationModule> Applications { get; }
    DbSet<Entitlement> Entitlements { get; }
    DbSet<RoleEntitlement> RoleEntitlements { get; }

    DbSet<Customer> Customers { get; }
    DbSet<CustomerContact> CustomerContacts { get; }
    DbSet<CustomerBranch> CustomerBranches { get; }

    DbSet<Supplier> Suppliers { get; }
    DbSet<SupplierContact> SupplierContacts { get; }
    DbSet<SupplierCertification> SupplierCertifications { get; }
    DbSet<SupplierBankAccount> SupplierBankAccounts { get; }

    DbSet<Process> Processes { get; }
    DbSet<ProcessOperator> ProcessOperators { get; }
    DbSet<Operator> Operators { get; }

    DbSet<MasterCard> MasterCards { get; }
    DbSet<MasterCardRevision> MasterCardRevisions { get; }
    DbSet<MasterCardProcessStep> MasterCardProcessSteps { get; }
    DbSet<MasterCardPrice> MasterCardPrices { get; }
    DbSet<MasterCardPriceHistory> MasterCardPriceHistories { get; }
    DbSet<BoxType> BoxTypes { get; }
    DbSet<Uom> Uoms { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

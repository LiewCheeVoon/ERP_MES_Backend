using System.Linq.Expressions;
using ErpMes.Application.Common.Interfaces;
using ErpMes.Domain.Auth;
using ErpMes.Domain.Authorization;
using ErpMes.Domain.Common;
using ErpMes.Domain.Erp.Customers;
using ErpMes.Domain.Erp.MasterCards;
using ErpMes.Domain.Erp.Suppliers;
using ErpMes.Domain.Mes.Processes;
using Microsoft.EntityFrameworkCore;

namespace ErpMes.Infrastructure.Persistence;

public class ErpMesDbContext(DbContextOptions<ErpMesDbContext> options)
    : DbContext(options), IErpMesDbContext
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AppRole> Roles => Set<AppRole>();
    public DbSet<AppUserRole> UserRoles => Set<AppUserRole>();
    public DbSet<AppUserSession> UserSessions => Set<AppUserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AccessAuditEntry> AccessAuditEntries => Set<AccessAuditEntry>();

    public DbSet<ApplicationModule> Applications => Set<ApplicationModule>();
    public DbSet<Entitlement> Entitlements => Set<Entitlement>();
    public DbSet<RoleEntitlement> RoleEntitlements => Set<RoleEntitlement>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerContact> CustomerContacts => Set<CustomerContact>();
    public DbSet<CustomerBranch> CustomerBranches => Set<CustomerBranch>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierContact> SupplierContacts => Set<SupplierContact>();
    public DbSet<SupplierCertification> SupplierCertifications => Set<SupplierCertification>();
    public DbSet<SupplierBankAccount> SupplierBankAccounts => Set<SupplierBankAccount>();

    public DbSet<Process> Processes => Set<Process>();
    public DbSet<ProcessOperator> ProcessOperators => Set<ProcessOperator>();
    public DbSet<Operator> Operators => Set<Operator>();

    public DbSet<MasterCard> MasterCards => Set<MasterCard>();
    public DbSet<MasterCardRevision> MasterCardRevisions => Set<MasterCardRevision>();
    public DbSet<MasterCardProcessStep> MasterCardProcessSteps => Set<MasterCardProcessStep>();
    public DbSet<MasterCardPrice> MasterCardPrices => Set<MasterCardPrice>();
    public DbSet<MasterCardPriceHistory> MasterCardPriceHistories => Set<MasterCardPriceHistory>();
    public DbSet<BoxType> BoxTypes => Set<BoxType>();
    public DbSet<Uom> Uoms => Set<Uom>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpMesDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Apply the soft-delete filter to every auditable entity.
            if (typeof(BaseAuditableEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(
                    parameter,
                    nameof(BaseAuditableEntity.IsDeleted)
                );
                var filter = Expression.Lambda(
                    Expression.Equal(property, Expression.Constant(false)),
                    parameter
                );

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
            }

            // Never allow SQL Server cascade hard-deletes.
            foreach (var foreignKey in entityType.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}

namespace ErpMes.Application.Authorization;

/// <summary>
/// Well-known entitlement codes. New entitlements can be added at runtime through the
/// maintenance API; these constants exist for endpoints and seeding.
/// </summary>
public static class Entitlements
{
    public const string ManageEntitlements = "erp.entitlements.manage";

    // Administration entitlements. erp.entitlements.manage is retained as the protected core
    // "full administration" marker; these finer-grained codes gate the individual admin areas.
    public const string AdminUsersManage = "erp.admin.users.manage";
    public const string AdminRolesManage = "erp.admin.roles.manage";
    public const string AdminCatalogManage = "erp.admin.catalog.manage";
    public const string AdminAuditRead = "erp.admin.audit.read";

    public const string ProductsRead = "erp.products.read";
    public const string ProductsWrite = "erp.products.write";

    public const string CustomersRead = "erp.customers.read";
    public const string CustomersWrite = "erp.customers.write";

    public const string SuppliersRead = "erp.suppliers.read";
    public const string SuppliersWrite = "erp.suppliers.write";

    public const string MasterCardsRead = "erp.mastercards.read";
    public const string MasterCardsWrite = "erp.mastercards.write";
    public const string MasterCardsPricingRead = "erp.mastercards.pricing.read";
    public const string MasterCardsPricingWrite = "erp.mastercards.pricing.write";

    public const string WorkOrdersRead = "mes.workorders.read";
    public const string WorkOrdersWrite = "mes.workorders.write";
    public const string WorkOrdersRelease = "mes.workorders.release";

    public const string ProcessesRead = "mes.processes.read";
    public const string ProcessesWrite = "mes.processes.write";
}

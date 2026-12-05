---
name: ef-migration
description: Add or review an EF Core migration for ErpMes. Use when entities, DbContext configurations, or seeded data change. Covers naming, soft-delete, filtered unique indexes, and the IsSeeded seeding rules.
---

# EF Core migrations for ErpMes

## Commands

Run from the repo root:

```powershell
dotnet ef migrations add <Name> --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
dotnet ef database update --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
dotnet ef migrations has-pending-model-changes --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
```

EF tooling resolves the Development connection string and user-secrets automatically. The local server is `(local)`; `.\SQLEXPRESS` does not exist.

## Entity checklist

- Entity inherits `BaseAuditableEntity`; keep `PascalCase` in C# and no data annotations.
- Configuration extends `AuditableEntityConfiguration<T>` and implements `ConfigureEntity`.
- Table names use the `ERP_` or `MES_` prefix plus plural `UPPER_SNAKE_CASE`. Column names come from the naming convention — never hard-code them.
- Keys are `int Id` identity (`long Id` for high-volume logs); FKs are `<EntitySingular>Id`.
- Relationships use `DeleteBehavior.Restrict` (the context forces it).
- Soft delete only: never hard-delete rows. `ErpMesDbContext` applies `!IsDeleted` globally; do not add that filter yourself.
- Any unique index on a business code must be filtered:

```csharp
entity.HasIndex(x => x.Code).IsUnique().HasFilter("[IS_DELETED] = 0");
```

## Seeding

`AuthSeeder` runs in Development and is idempotent.

- Add new entitlements and roles as rows; never rewrite existing codes.
- Mark seeded grants `IsSeeded = true` (`RoleEntitlement`, `AppUserRole`) so an administrator's removal is not undone.
- Never touch grants with `IsSeeded = false` (admin-created).
- Never restore a seeded grant that exists as a soft-deleted row.

## Finish

1. `has-pending-model-changes` reports no pending changes.
2. The migration is applied to the dev database.
3. `dotnet test` is green.
4. The migration and seeder changes are committed together (no push).

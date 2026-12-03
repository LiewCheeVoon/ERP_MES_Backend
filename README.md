# ErpMes Backend

Backend API for an ERP + MES platform: ASP.NET Core Web API on .NET 10, EF Core 10, and SQL Server, organized as a 4-project Clean Architecture solution.

## Stack

| Area | Choice |
| --- | --- |
| Runtime | .NET 10 / C# 14 |
| API | ASP.NET Core Web API |
| Data | EF Core 10 + SQL Server |
| Auth | JWT access token + HttpOnly refresh cookie |
| Authorization | Roles + data-driven entitlements |
| Docs | Swagger / OpenAPI (Development) |

## Repository layout

```
src/
  ErpMes.Domain/          entities, BaseAuditableEntity
  ErpMes.Application/     use cases, DTOs, interfaces, options
  ErpMes.Infrastructure/  EF Core context, configurations, migrations, seeding, security services
  ErpMes.API/             controllers, authentication/authorization wiring, Program.cs
```

See [AGENTS.md](AGENTS.md) for project conventions (naming, soft delete, entitlements, DI, commands).

## Prerequisites

- .NET 10 SDK
- A reachable SQL Server instance (the Development default is the local default instance `(local)`; see [Database configuration](#database-configuration))
- `dotnet-ef` 10.0.x

## Database configuration

The API reads a single connection string, `ConnectionStrings:DefaultConnection`, through the standard .NET configuration stack — so any SQL Server instance (local default, `.\SQLEXPRESS`, a named or remote instance, or Azure SQL) works without code changes.

The Development default (`appsettings.Development.json`) points at the local default instance with Windows authentication:

```
Server=(local);Database=ErpMesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Override it with any of the standard mechanisms (highest precedence first):

| Mechanism | Example |
| --- | --- |
| Environment variable | `ConnectionStrings__DefaultConnection="Server=.\SQLEXPRESS;Database=ErpMesDb;Trusted_Connection=True;TrustServerCertificate=True"` |
| User-secret | `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<value>" --project src/ErpMes.API` |
| `appsettings.<Environment>.json` | Edit the `ConnectionStrings:DefaultConnection` value |
| Command line | `dotnet run --project src/ErpMes.API --ConnectionStrings:DefaultConnection="<value>"` |

Examples for other common targets:

| Target | Connection string |
| --- | --- |
| SQL Server Express | `Server=.\SQLEXPRESS;Database=ErpMesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| Named instance | `Server=localhost\INSTANCE;Database=ErpMesDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| Remote / SQL login | `Server=db.example.com;Database=ErpMesDb;User ID=erpmes;Password=<password>;TrustServerCertificate=True;MultipleActiveResultSets=true` |

Only Development ships with a default connection string. For other environments (`Production`, `Staging`, etc.) provide `ConnectionStrings:DefaultConnection` via environment variable, user-secret, or `appsettings.Production.json` — otherwise startup fails fast with `Connection string 'DefaultConnection' is not configured.`

The database-backed test suite resolves its server independently: it defaults to `(local)` and can be redirected with `ERPMES_TEST_SQL_CONNECTION_STRING` (see [Tests](#tests)).

## Getting started

1. Restore and build:

   ```powershell
   dotnet build
   ```

2. Configure secrets for the API project:

   ```powershell
   dotnet user-secrets init --project src/ErpMes.API
   dotnet user-secrets set "Jwt:SigningKey" "<random 32+ byte key>" --project src/ErpMes.API
   dotnet user-secrets set "Seed:AdminPassword" "<strong dev password>" --project src/ErpMes.API
   ```

   The API fails fast if `Jwt:SigningKey` is missing. If `Seed:AdminPassword` is unset, roles and entitlements are still seeded but no admin user is created.

3. Apply migrations:

   ```powershell
   dotnet ef database update --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
   ```

4. Run the API:

   ```powershell
   dotnet run --project src/ErpMes.API
   ```

   - API: <http://localhost:5152>
   - Swagger: <http://localhost:5152/swagger>
   - Health: <http://localhost:5152/health>

In Development the API seeds applications, entitlements, roles, and an `admin` user on startup. The seeded admin username is `admin`; its password comes from `Seed:AdminPassword`. It also seeds three demo customers (`C-1001`–`C-1003`), three demo suppliers (`S-2001`–`S-2003`), six operators (`OP-001`–`OP-006`), and ten demo processes (`PTX`–`TY`) when their tables are empty.

## Authentication

| Endpoint | Purpose |
| --- | --- |
| `POST /api/auth/login` | Returns an access token and session expiry, sets the refresh cookie |
| `POST /api/auth/refresh` | Rotates the refresh token and returns a new access token |
| `POST /api/auth/logout` | Revokes the current session and refresh token, clears the cookie |
| `POST /api/auth/logout-all` | Revokes every session and refresh token for the current user |
| `GET /api/auth/me` | Returns the current user with applications, roles, and entitlements |

Sessions have an **absolute lifetime** (`Auth:SessionLifetimeMinutes`, default `240` = 4 hours). Refresh rotation never extends a session past that point. Access tokens live 15 minutes and are clamped to the session end. Refresh tokens are stored as hashes and are limited to `Auth:RefreshTokenDays`; the login response includes `sessionExpiresAtUtc` so the SPA can schedule re-login.

Logout ends the current session. `POST /api/auth/logout-all` (authenticated) ends every session for the current user, which is useful for “sign out everywhere” after a lost device or suspected compromise. Because the JWT handler re-validates the session (`sid`) on every authenticated request, a revoked session rejects its access token on the next call instead of waiting for the 15-minute token to expire.

## Authorization

Users receive roles; roles receive entitlements such as `erp.products.read`. Endpoints declare requirements with:

```csharp
[HasEntitlement("erp.products.read")]
```

Maintenance endpoints under `/api/admin` manage applications, entitlements, and role assignments. Entitlement codes are immutable after creation; disable via `IsActive = false` instead of deleting.

## Customer module

Manages customer accounts with billing profile, sales terms, contacts, and branches.

| Endpoint | Entitlement | Purpose |
| --- | --- | --- |
| `GET /api/customers?search=&status=&page=1&pageSize=10` | `erp.customers.read` | Paged list; search matches code, name, email, industry, and city |
| `GET /api/customers/{id}` | `erp.customers.read` | Customer with contacts and branches |
| `POST /api/customers` | `erp.customers.write` | Create; returns `201` and a `Location` header |
| `PUT /api/customers/{id}` | `erp.customers.write` | Update the customer with its contacts and branches |
| `POST /api/customers/{id}/suspend` | `erp.customers.write` | Set status to `Suspended` |
| `POST /api/customers/{id}/activate` | `erp.customers.write` | Set status to `Active` |
| `DELETE /api/customers/{id}` | `erp.customers.write` | Soft delete; the code can be reused |

- Tables: `ERP_CUSTOMERS`, `ERP_CUSTOMER_CONTACTS`, `ERP_CUSTOMER_BRANCHES`.
- Customer codes are trimmed, upper-cased, and unique among non-deleted rows (`409` on duplicates).
- Page size defaults to 10 and is capped at 100. Status is serialized as `Active` or `Suspended`.
- Contacts and branches are written with the customer as one aggregate: rows with an `id` are updated, rows without one are added, and omitted rows are soft-deleted.
- Validation rejects malformed emails, invalid pay terms, pay methods, punctuality values, and negative credit amounts.
- `Admin` and `Planner` can read and write; `Operator`, `Quality`, and `Viewer` are read-only.

## Supplier module

Manages supplier accounts with their purchasing profile, payment terms, contacts, certifications, and bank accounts. The supplier's stock/pricing tab is a separate follow-up module.

| Endpoint | Entitlement | Purpose |
| --- | --- | --- |
| `GET /api/suppliers?search=&status=&page=1&pageSize=10` | `erp.suppliers.read` | Paged list; search matches code, name, email, industry, city, state, and country |
| `GET /api/suppliers/{id}` | `erp.suppliers.read` | Supplier with contacts, certifications, and bank accounts |
| `POST /api/suppliers` | `erp.suppliers.write` | Create; returns `201` and a `Location` header |
| `PUT /api/suppliers/{id}` | `erp.suppliers.write` | Update the supplier with its contacts, certifications, and bank accounts |
| `POST /api/suppliers/{id}/suspend` | `erp.suppliers.write` | Set status to `Suspended` |
| `POST /api/suppliers/{id}/activate` | `erp.suppliers.write` | Set status to `Active` |
| `DELETE /api/suppliers/{id}` | `erp.suppliers.write` | Soft delete; the code can be reused |

- Tables: `ERP_SUPPLIERS`, `ERP_SUPPLIER_CONTACTS`, `ERP_SUPPLIER_CERTIFICATIONS`, `ERP_SUPPLIER_BANK_ACCOUNTS`.
- Supplier codes are trimmed, upper-cased, and unique among non-deleted rows (`409` on duplicates).
- Page size defaults to 10 and is capped at 100. Status is serialized as `Active` or `Suspended`.
- Contacts, certifications, and bank accounts are written with the supplier as one aggregate: rows with an `id` are updated, rows without one are added, and omitted rows are soft-deleted.
- Validation rejects malformed emails and payment methods/terms outside the supported lists; `industry`, `state`, and `country` are free text.
- `Admin` and `Planner` can read and write; `Operator`, `Quality`, and `Viewer` are read-only.

## Process Maintenance module

Manages the production process master: process codes, names, descriptions, performance benchmarks, setup/setting time, and the operators qualified for each process. Operators are seeded reference data for the demo; there is no operator administration API yet.

| Endpoint | Entitlement | Purpose |
| --- | --- | --- |
| `GET /api/processes?search=&page=1&pageSize=20` | `mes.processes.read` | Paged list; search matches process code, name, and description |
| `GET /api/processes/operators` | `mes.processes.read` | Active operators for the operator picker |
| `GET /api/processes/{id}` | `mes.processes.read` | Process with its assigned operators |
| `POST /api/processes` | `mes.processes.write` | Create; returns `201` and a `Location` header |
| `PUT /api/processes/{id}` | `mes.processes.write` | Update the process and its operator assignments |
| `DELETE /api/processes/{id}` | `mes.processes.write` | Soft delete the process and its assignments; the code can be reused |

- Tables: `MES_PROCESSES`, `MES_PROCESS_OPERATORS`, `MES_OPERATORS`.
- Process codes are trimmed, upper-cased, and unique among non-deleted rows (`409` on duplicates).
- Page size defaults to 20 (matching the reference screen) and is capped at 100.
- The performance benchmark is `productionUnits ÷ timeRequiredMin`, returned as `N units / minute` and left blank when the time is zero.
- Operators are written with the process as one aggregate list; duplicate ids, unknown ids, and inactive operators are rejected.
- Setting minutes are forced to `0` when setup is not required, and negative measurements are rejected.
- `DELETE` soft-deletes the process and its operator assignments, freeing the code for reuse.
- `Admin` and `Planner` can read and write; `Operator`, `Quality`, and `Viewer` are read-only.

## Tests

The suite uses xUnit:

| Project | Coverage |
| --- | --- |
| `tests/ErpMes.DependencyInjection.Tests` | Service graph, lifetimes, option validation (no database) |
| `tests/ErpMes.Application.Tests` | `AuthService`, `AuthorizationAdminService`, `CustomerService`, `SupplierService`, `ProcessService`, sessions, entitlements |
| `tests/ErpMes.API.Tests` | Login, refresh, logout, logout-all, customers, suppliers, processes, 401/403, admin guardrails |

Database-backed tests create a unique `ErpMesTests_{guid}` database on the local default SQL Server instance `(local)` and drop it afterwards. The configured login must be able to create and drop databases. To use another server, set:

```powershell
$env:ERPMES_TEST_SQL_CONNECTION_STRING = "Server=<host>;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
dotnet test
```

## Common commands

| Task | Command |
| --- | --- |
| Build | `dotnet build` |
| Test | `dotnet test` |
| Run API | `dotnet run --project src/ErpMes.API` |
| Add migration | `dotnet ef migrations add <Name> --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API` |
| Update database | `dotnet ef database update --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API` |

## Frontend

The React SPA runs on `http://localhost:5173`. CORS policy `AllowReactDev` allows that origin with credentials.

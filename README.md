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

In Development the API seeds applications, entitlements, roles, and an `admin` user on startup. The seeded admin username is `admin`; its password comes from `Seed:AdminPassword`. It also seeds three demo customers (`C-1001`–`C-1003`), three demo suppliers (`S-2001`–`S-2003`), six operators (`OP-001`–`OP-006`), ten demo processes (`PTX`–`TY`), master-card lookups (box types and UOMs), and three demo master cards (`MST10001`–`MST10003`) when their tables are empty.

### Running from Visual Studio

Open `ErpMes.slnx` and set `ErpMes.API` as the startup project in Solution Explorer. Follow the setup steps above to configure `Jwt:SigningKey` and apply migrations; set `Seed:AdminPassword` if you want a local admin account. Select **Build → Build Solution**, choose a launch profile, and press **F5**.

[`src/ErpMes.API/Properties/launchSettings.json`](src/ErpMes.API/Properties/launchSettings.json) defines three profiles:

| Profile | Host | URL |
| --- | --- | --- |
| `http` | Kestrel | `http://localhost:5152` |
| `https` | Kestrel | `https://localhost:7133` |
| `IIS Express` | IIS Express | `https://localhost:44346` |

Notes:

- All three profiles use the Development connection string and user-secrets. Swagger UI and demo seeding are enabled only in the `Development` environment.
- The root URL (`/`) has no page. Open `/swagger` directly, or set the profile's `launchUrl` to `swagger` (the IIS Express profile already does).

## Authentication

| Endpoint | Purpose |
| --- | --- |
| `POST /api/auth/login` | Returns an access token and session expiry, sets the refresh cookie |
| `POST /api/auth/refresh` | Rotates the refresh token and returns a new access token |
| `POST /api/auth/logout` | Revokes the current session and refresh token, clears the cookie |
| `POST /api/auth/logout-all` | Revokes every session and refresh token for the current user |
| `GET /api/auth/me` | Returns the current user with applications, roles, and entitlements |
| `POST /api/auth/change-password` | Changes the current user's password and clears the must-change flag |

Sessions have an **absolute lifetime** (`Auth:SessionLifetimeMinutes`, default `240` = 4 hours). Refresh rotation never extends a session past that point. Access tokens live 15 minutes and are clamped to the session end. Refresh tokens are stored as hashes and are limited to `Auth:RefreshTokenDays`; the login response includes `sessionExpiresAtUtc` so the SPA can schedule re-login.

Logout ends the current session. `POST /api/auth/logout-all` (authenticated) ends every session for the current user, which is useful for “sign out everywhere” after a lost device or suspected compromise. Because the JWT handler re-validates the session (`sid`) on every authenticated request, a revoked session rejects its access token on the next call instead of waiting for the 15-minute token to expire.

### Local login and using the Bearer token in Swagger

Development seeds an `admin` user only when `Seed:AdminPassword` is set. Retrieve the configured password:

```powershell
dotnet user-secrets list --project src/ErpMes.API | Select-String 'Seed:AdminPassword'
```

The user name is `admin` unless `Seed:AdminUserName` overrides it. To get an access token and call authenticated endpoints from Swagger:

1. Open <http://localhost:5152/swagger>.
2. Expand `POST /api/auth/login`, choose **Try it out**, and send:

   ```json
   { "userName": "admin", "password": "<Seed:AdminPassword>" }
   ```

3. Copy `accessToken` from the response.
4. Click **Authorize** (top right), paste the token **without** the `Bearer ` prefix, and confirm.

The access token is valid for 15 minutes; repeat the login when it expires. Swagger does not need the HttpOnly refresh cookie.

From the command line:

```powershell
$login = Invoke-RestMethod -Method Post -Uri http://localhost:5152/api/auth/login `
  -ContentType 'application/json' `
  -Body (@{ userName = 'admin'; password = '<Seed:AdminPassword>' } | ConvertTo-Json)

$login.accessToken
```

### Authentication model (architecture decision)

Authentication uses a **JWT + HttpOnly-cookie hybrid** — a deliberate, industry-recognized choice that this project intentionally keeps:

| Credential | Transport | Used for |
| --- | --- | --- |
| **JWT access token** (15 min) | `Authorization: Bearer` header | Authenticates every API request |
| **Refresh token** (opaque, hashed) | HttpOnly cookie `erpmes.refresh_token` | Only `/api/auth/refresh`; renews the access token |

Why this shape:

- **CSRF is a non-issue on the access path.** The browser never attaches the access token automatically; the refresh cookie is scoped to `/api/auth` and `SameSite=Lax`, so ordinary same-site requests can't carry it either.
- **Non-browser clients stay trivial.** Swagger, mobile, and machine-to-machine consumers send the header token directly and never deal with cookies.
- **Entitlements travel in the token.** Roles and entitlements are JWT claims, so authorization needs no per-request join — only the revocation check below touches the database.
- **Revocation is immediate.** The JWT is *not* stateless: the `OnTokenValidated` handler re-checks the `sid` claim against `ERP_USER_SESSIONS` on every request, so logout, role/entitlement changes, suspension, and refresh-token reuse all take effect on the next call instead of at expiry.
- **Refresh tokens are unreadable at rest** (SHA-256 hashes), rotate within the session, and reuse of a revoked token ends every session for the user.

The one accepted trade-off is **XSS exposure**: the access token is visible to browser JavaScript. This is bounded by the 15-minute lifetime, immediate revocation, and a client-side contract — the React SPA must keep the access token **in memory only** and never persist it to `localStorage`/`sessionStorage`.

We intentionally **remain on this hybrid** rather than moving to a BFF or a pure HttpOnly-cookie session, because the project has first-class non-browser consumers (Swagger, potential mobile/integrations) and already has the server-side revocation that a cookie session would provide. Revisit this decision only if the SPA's XSS surface becomes the dominant risk or browser clients outgrow the non-browser path.

## Authorization

Users receive roles; roles receive entitlements such as `erp.products.read`. Endpoints declare requirements with:

```csharp
[HasEntitlement("erp.products.read")]
```

Maintenance endpoints under `/api/admin` manage applications, entitlements, roles, and users. Entitlement codes are immutable after creation; disable via `IsActive = false` instead of deleting.

Administration is split into fine-grained entitlements instead of a single "manage entitlements" code, so a helpdesk operator can manage users without being able to change roles or the permission catalog:

| Entitlement | Area |
| --- | --- |
| `erp.admin.users.manage` | Create, edit, suspend, and assign roles to users |
| `erp.admin.roles.manage` | Create, edit, and retire roles and their entitlements |
| `erp.admin.catalog.manage` | Manage applications and the entitlement catalog |
| `erp.admin.audit.read` | Read the access audit trail |
| `erp.entitlements.manage` | Retained protected core marker; held by Admin only |

The four `erp.admin.*` entitlements (plus `erp.entitlements.manage`) are protected: they cannot be disabled, deleted, or removed from the `Admin` role.

## Administration module

Manages users, roles and permissions, and the access audit trail. This replaces the reference portal's separate "Roles & Responsibility" and "Roles Access Permission" screens with one roles-and-permissions view.

| Endpoint | Entitlement | Purpose |
| --- | --- | --- |
| `GET /api/admin/users?search=&isActive=&roleId=&page=1&pageSize=20` | `erp.admin.users.manage` | Paged user list; search matches user name, display name, short name, and email |
| `GET /api/admin/users/{id}` | `erp.admin.users.manage` | User profile, roles, and effective access |
| `GET /api/admin/users/{id}/effective-access` | `erp.admin.users.manage` | Entitlements grouped by application with granting roles |
| `POST /api/admin/users` | `erp.admin.users.manage` | Create with an initial password (must change on first login); returns `201` |
| `PUT /api/admin/users/{id}` | `erp.admin.users.manage` | Update profile fields (display name, short name, contact number, email) |
| `PUT /api/admin/users/{id}/roles` | `erp.admin.users.manage` | Replace the user's roles; revokes the user's sessions |
| `PUT /api/admin/users/{id}/status` | `erp.admin.users.manage` | Suspend or reactivate; suspending revokes sessions |
| `POST /api/admin/users/{id}/revoke-sessions?reason=` | `erp.admin.users.manage` | Revoke all active sessions and refresh tokens |
| `GET /api/admin/roles` | `erp.admin.roles.manage` | List roles with user and entitlement counts |
| `GET /api/admin/roles/{id}` | `erp.admin.roles.manage` | Role detail |
| `POST /api/admin/roles` | `erp.admin.roles.manage` | Create a custom role; returns `201` |
| `PUT /api/admin/roles/{id}` | `erp.admin.roles.manage` | Update a role's name and description |
| `DELETE /api/admin/roles/{id}` | `erp.admin.roles.manage` | Retire a custom role with no members |
| `GET /api/admin/roles/{id}/members` | `erp.admin.roles.manage` | Users assigned to the role |
| `GET /api/admin/roles/{id}/entitlements` | `erp.admin.roles.manage` | Entitlements granted to the role |
| `PUT /api/admin/roles/{id}/entitlements` | `erp.admin.roles.manage` | Replace the role's entitlements; revokes affected sessions |
| `POST /api/admin/roles/{id}/entitlements/{entitlementId}` | `erp.admin.roles.manage` | Add one entitlement |
| `DELETE /api/admin/roles/{id}/entitlements/{entitlementId}` | `erp.admin.roles.manage` | Remove one entitlement |
| `GET /api/admin/applications` | `erp.admin.catalog.manage` | List applications |
| `GET /api/admin/entitlements?applicationModuleId=` | `erp.admin.catalog.manage` | List entitlements, optionally per application |
| `GET /api/admin/audit?search=&action=&targetType=&page=1&pageSize=20` | `erp.admin.audit.read` | Paged access-change history |

- Tables: `ERP_USERS` (extended), `ERP_ROLES` (extended), `ERP_USER_ROLES`, `ERP_ROLE_ENTITLEMENTS`, `ERP_ACCESS_AUDIT`.
- User names and emails are normalized and unique among non-deleted rows (`409` on duplicates). User names are immutable in v1.
- New users are created with `mustChangePassword = true` and an administrator-set initial password; the flag clears on `POST /api/auth/change-password`. Changing the password ends every other session.
- The last active administrator cannot be suspended or lose the `Admin` role, and built-in roles cannot be renamed or deleted.
- User and role edits accept an optional `concurrencyStamp`; a stale stamp is rejected with `409`.
- Access changes (users, roles, entitlements, applications) are written to `ERP_ACCESS_AUDIT` atomically with the change, capturing the actor, target, reason, and a JSON diff. Entries are append-only.
- Development seeding tracks its own role and user grants (`IsSeeded`). The seeder adds newly defined seeded grants and backfills the flag on existing ones, but never re-adds a grant an administrator removed, and leaves manually created grants untouched.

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

## Master Card module

Manages customer-owned product master cards. A card carries a stable identity and status; its specification, process requirements, artwork, and routing live on versioned revisions. Specification and routing edits target the latest revision; creating a revision copies the previous one. Pricing is card-level (shared across revisions) with append-only history.

| Endpoint | Entitlement | Purpose |
| --- | --- | --- |
| `GET /api/customers/{customerId}/master-cards?search=&isActive=&sortBy=&sortDescending=&page=1&pageSize=20` | `erp.mastercards.read` | Paged card list; search matches card number, model, and part code |
| `POST /api/customers/{customerId}/master-cards` | `erp.mastercards.write` | Create card with its first revision; returns `201` and a `Location` header |
| `GET /api/master-cards/{id}` | `erp.mastercards.read` | Card with the latest revision and revision summaries |
| `PUT /api/master-cards/{id}` | `erp.mastercards.write` | Update the latest revision and card status |
| `POST /api/master-cards/{id}/revisions` | `erp.mastercards.write` | Create a new revision by copying the latest one |
| `DELETE /api/master-cards/{id}` | `erp.mastercards.write` | Soft delete the card, its revisions, steps, and pricing |
| `GET /api/master-cards/{id}/revisions/{version}` | `erp.mastercards.read` | A specific revision |
| `GET /api/master-cards/{id}/revisions/{version}/artwork` | `erp.mastercards.read` | Download the revision artwork |
| `PUT /api/master-cards/{id}/revisions/{version}/artwork` | `erp.mastercards.write` | Upload artwork to the latest revision (JPEG/PNG/WebP/GIF, ≤ 5 MB) |
| `GET /api/master-cards/{id}/export?version=` | `erp.mastercards.read` | Download a PDF of the revision spec, process flow, and artwork |
| `GET /api/master-cards/{id}/pricing` | `erp.mastercards.pricing.read` | Current prices |
| `PUT /api/master-cards/{id}/pricing` | `erp.mastercards.pricing.write` | Save the pricing grid as one aggregate |
| `GET /api/master-cards/{id}/pricing/history` | `erp.mastercards.pricing.read` | Append-only price change history |
| `GET /api/master-cards/lookups` | `erp.mastercards.read` | Box types and UOMs for the pickers |
| `POST /api/master-cards/lookups/box-types` / `/uoms` | `erp.mastercards.write` | Add a box type or UOM lookup |

- Tables: `ERP_MASTER_CARDS`, `ERP_MASTER_CARD_REVISIONS`, `ERP_MASTER_CARD_PROCESS_STEPS`, `ERP_MASTER_CARD_PRICES`, `ERP_MASTER_CARD_PRICE_HISTORY`, `ERP_MASTER_CARD_BOX_TYPES`, `ERP_MASTER_CARD_UOMS`.
- Card numbers are trimmed, upper-cased, and unique across all non-deleted cards (`409` on duplicates).
- A revision snapshots each process step's code, name, benchmark inputs, and operator names, so later Process Maintenance edits don't rewrite history. Each process can appear at most once per flow.
- Each `(packageCode, quantity)` pair has one current price; prior values are recorded in history. Currency is captured from the customer when the price is saved.
- Send the latest revision's `concurrencyStamp` with an update for a friendly `409` on stale edits. A SQL Server `rowversion` column additionally rejects simultaneous writes at the database level.
- Only the latest revision can be changed: specification edits and artwork uploads against an older revision are rejected.
- Approval fields (`approvedAtUtc`, `approvedBy`) are persisted but no approval workflow is wired yet.
- `Admin` and `Planner` can read and write cards and pricing; `Operator`, `Quality`, and `Viewer` can read cards but not pricing.

## Tests

The suite uses xUnit:

| Project | Coverage |
| --- | --- |
| `tests/ErpMes.DependencyInjection.Tests` | Service graph, lifetimes, option validation (no database) |
| `tests/ErpMes.Application.Tests` | `AuthService`, `AuthorizationAdminService`, `CustomerService`, `SupplierService`, `ProcessService`, `MasterCardService`, sessions, entitlements |
| `tests/ErpMes.API.Tests` | Login, refresh, logout, logout-all, customers, suppliers, processes, master cards, 401/403, admin guardrails |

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

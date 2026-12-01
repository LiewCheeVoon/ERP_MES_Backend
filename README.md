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
- SQL Server reachable through the local default instance `(local)` (`.\SQLEXPRESS` is not assumed)
- `dotnet-ef` 10.0.x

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

In Development the API seeds applications, entitlements, roles, and an `admin` user on startup. The seeded admin username is `admin`; its password comes from `Seed:AdminPassword`.

## Authentication

| Endpoint | Purpose |
| --- | --- |
| `POST /api/auth/login` | Returns an access token and session expiry, sets the refresh cookie |
| `POST /api/auth/refresh` | Rotates the refresh token and returns a new access token |
| `POST /api/auth/logout` | Revokes the current session and refresh token, clears the cookie |
| `POST /api/auth/logout-all` | Revokes every session and refresh token for the current user |
| `GET /api/auth/me` | Returns the current user with applications, roles, and entitlements |

Sessions have an **absolute lifetime** (`Auth:SessionLifetimeMinutes`, default `240` = 4 hours). Refresh rotation never extends a session past that point. Access tokens live 15 minutes and are clamped to the session end. Refresh tokens are stored as hashes and are limited to `Auth:RefreshTokenDays`; the login response includes `sessionExpiresAtUtc` so the SPA can schedule re-login.

Logout ends the current session. `POST /api/auth/logout-all` (authenticated) ends every session for the current user, which is useful for “sign out everywhere” after a lost device or suspected compromise. Access tokens are stateless, so a token already issued can remain valid for up to its 15-minute lifetime.

## Authorization

Users receive roles; roles receive entitlements such as `erp.products.read`. Endpoints declare requirements with:

```csharp
[HasEntitlement("erp.products.read")]
```

Maintenance endpoints under `/api/admin` manage applications, entitlements, and role assignments. Entitlement codes are immutable after creation; disable via `IsActive = false` instead of deleting.

## Tests

The suite uses xUnit:

| Project | Coverage |
| --- | --- |
| `tests/ErpMes.DependencyInjection.Tests` | Service graph, lifetimes, option validation (no database) |
| `tests/ErpMes.Application.Tests` | `AuthService`, `AuthorizationAdminService`, sessions, entitlements |
| `tests/ErpMes.API.Tests` | Login, refresh, logout, logout-all, 401/403, admin guardrails |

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

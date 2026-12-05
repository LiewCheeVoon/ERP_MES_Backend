# ErpMes Backend — Project Rules & Architecture

## 1. Stack & Layout

- ASP.NET Core Web API on .NET 10 (C# 14); EF Core 10; SQL Server.
- Solution file is `ErpMes.slnx` (new XML format). `dotnet build` from the repo root works.
- 4-project Clean Architecture under `src/`:
  - `ErpMes.Domain` — entities, `BaseAuditableEntity`. No external deps, no data annotations.
  - `ErpMes.Application` — use cases, DTOs, options, interfaces (`IErpMesDbContext`, `ICurrentUserService`), exceptions.
  - `ErpMes.Infrastructure` — `ErpMesDbContext`, `IEntityTypeConfiguration<T>` mappings, interceptor, migrations, seeder, JWT/password services.
  - `ErpMes.API` — controllers, auth/authorization wiring, `Program.cs`.
- Today the vertical slices are `Auth`, `Authorization`, `Erp/Customers`, `Erp/Suppliers`, `Erp/MasterCards`, and `Mes/Processes`. Add new slices under each project when business entities land.

## 2. Commands

```powershell
dotnet build
dotnet test
dotnet run --project src/ErpMes.API                     # default: http://localhost:5152 (Development)
dotnet ef migrations add <Name> --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
dotnet ef database update --project src/ErpMes.Infrastructure --startup-project src/ErpMes.API
```

- Local SQL Server is the **default instance** `(local)` — `.\SQLEXPRESS` is not installed. Connection string lives in `appsettings.Development.json`.
- Health check: `GET /health`. Swagger: `/swagger`.
- EF tooling resolves the Development connection string and user-secrets without setting `ASPNETCORE_ENVIRONMENT` manually.

## 3. Secrets (required to run)

Set via `dotnet user-secrets` (project `src/ErpMes.API`); never in `appsettings*.json`:

```
Jwt:SigningKey     # >= 32 bytes; startup throws if missing
Seed:AdminPassword # optional — if empty, roles/entitlements still seed but no admin user is created
```

`Program.cs` reads these at startup and fails fast when the signing key is absent. Seeding (`AuthSeeder`) runs automatically in Development on startup and is idempotent.

## 4. Database, Naming & Soft-Delete (STRICT)

- **Naming:** `UPPER_SNAKE_CASE` tables/columns via `EFCore.NamingConventions` (`.UseUpperSnakeCaseNamingConvention()`). C# stays `PascalCase`.
- **Table prefixes:** `ERP_` (products, users, entitlements, …) and `MES_` (shop-floor) via `IEntityTypeConfiguration<T>`. Default `dbo` schema.
- **Keys:** auto-increment `int Id` (`long Id` for high-volume logs) via `IDENTITY(1,1)`; FKs named `<EntitySingular>Id`.
- **Audit fields:** every entity inherits `BaseAuditableEntity`; the `AuditableEntityInterceptor` populates audit columns from `ICurrentUserService` + `TimeProvider`.
- **Configs:** extend `Infrastructure/Persistence/Configurations/AuditableEntityConfiguration<T>` (sets PK/identity + audit columns), then implement `ConfigureEntity`.
- **Soft delete only:** the interceptor converts `Deleted` → `Modified` with `IsDeleted=true`; `ErpMesDbContext` adds a global `!IsDeleted` query filter and forces `DeleteBehavior.Restrict` on all FKs.
- **Filtered unique indexes:** any unique index on a business code (e.g. `CODE`, `NORMALIZED_USER_NAME`, `TOKEN_HASH`) must include `.HasFilter("[IS_DELETED] = 0")` so soft-deleted codes can be reused.

## 5. Dependency Injection

- Application services are auto-registered by Scrutor with `.AsMatchingInterface()`: name the class `FooService` and its interface `IFooService`, and implement `IScopedService` — no manual registration needed. The marker itself is not published as a service.
- Cross-cutting services (`ICurrentUserService`, `IPasswordHasher`, `IJwtTokenService`, `AuthSeeder`) are registered in `AddApplication` / `AddInfrastructure` / `AddAuthInfrastructure`.
- All options are registered and validated in `ErpMes.API/Configuration/AuthOptionsRegistration.cs` (`AddAuthOptions`). Add new options and `ValidateOnStart` rules there.
- `ErpMesDbContext` and `DbContextOptions<ErpMesDbContext>` must stay **scoped**: `AuditableEntityInterceptor` depends on the scoped `ICurrentUserService`. A singleton options lifetime would capture the first request's user.
- `tests/ErpMes.DependencyInjection.Tests` validates the graph, lifetimes, and option rules. `tests/ErpMes.Application.Tests` and `tests/ErpMes.API.Tests` cover auth/admin behavior. Run `dotnet test` after changes.

## 6. Authentication & Entitlements

- **Auth flow:** `POST /api/auth/login` returns a 15-minute JWT and creates a session in `ERP_USER_SESSIONS` with an **absolute** expiry (`Auth:SessionLifetimeMinutes`, default 240 = 4 hours). The 7-day refresh token is set in an HttpOnly cookie (`/api/auth`, SameSite=Lax) and rotates within the same session; refresh cannot extend the session. Access-token expiry is clamped to the session end. Reuse of a revoked token revokes all active sessions for that user. Logout revokes the current session and token; `POST /api/auth/logout-all` revokes every session for the authenticated user.
- **Session claims:** JWTs include `sid` (session id) alongside `sub`, `name`, `email`, `jti`, `role[]`, and `entitlement[]`.
- **Storage:** refresh tokens are stored as SHA-256 hashes only (`ERP_REFRESH_TOKENS.TOKEN_HASH`), never plaintext.
- **Authorization model:** `ApplicationModule` → `Entitlement` → `RoleEntitlement` → `AppRole` → `AppUserRole` → `AppUser`. Effective entitlements = union across a user's roles; they're emitted as `entitlement` claims in the JWT.
- **Dynamic policies:** use `[HasEntitlement("erp.products.read")]` on controllers/actions. `EntitlementPolicyProvider` resolves the `Entitlement:<code>` prefix; no per-entitlement policy registration exists. Adding an entitlement is a DB row (admin API) + the attribute on the endpoint.
- **Invariants:** entitlement and application codes are lowercase, hierarchical, and immutable after creation; disable via `IsActive=false`, soft-delete only. `erp.entitlements.manage` cannot be deleted/disabled or removed from the `Admin` role. Role-entitlement changes revoke affected users' sessions and refresh tokens; the JWT handler re-validates the session (`sid`) on every authenticated request, so revoked access tokens are rejected immediately rather than at expiry.
- Custom exceptions (`NotFoundException`, `ConflictException`, `ValidationException`, `UnauthorizedException`) map to RFC 7807 `ProblemDetails` in `GlobalExceptionHandler` — add a mapping when adding a new exception.

## 7. API & React Integration

- **CORS:** named policy `AllowReactDev` allows `http://localhost:5173` with credentials.
- **JSON:** `camelCase`; never expose EF entities — map to request/response DTOs.
- **Async:** all controllers/EF queries use `async`/`await` + `CancellationToken`; `AsNoTracking()` for read-only queries.
- JWT bearer + Swagger Bearer security are wired in `Program.cs`; `UseAuthentication()` runs before `UseAuthorization()`.

## 8. Tests

- `dotnet test` runs all suites.
- Database-backed tests (`ErpMes.Application.Tests`, `ErpMes.API.Tests`) create and drop a unique `ErpMesTests_*` database on the local default instance `(local)`.
- Override the server with `ERPMES_TEST_SQL_CONNECTION_STRING`; the fixture appends a unique database name and drops it on dispose.
- `ErpMes.DependencyInjection.Tests` needs no database.
- Database tests run serially in the `Database` collection and reset via Respawn between tests.
- `ErpMes.Testing` is a shared non-test library with the SQL Server fixture, option config, and seed helpers.

## 9. Git Workflow

- **Never push to a remote without the user's explicit confirmation.** Commit locally when asked, then stop and ask before `git push`.
- This covers every push form: `git push`, `git push --force`, tag pushes, and pushes run through wrappers such as `git -C <path> push`.
- A global OpenCode permission rule resolves `git push` to `ask`, so each push needs a fresh approval. Never treat an earlier approval as standing consent for a later push.

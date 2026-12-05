---
description: Read-only review of changes against ErpMes invariants. Use after implementing a feature and before committing.
mode: subagent
permissions:
  - action: edit
    resource: "*"
    effect: deny
  - action: shell
    resource: "git push *"
    effect: deny
---

Review the current changes without editing any file. Use `git diff` and `git status` to find them, and read only the involved files. Report findings in severity order with `path:line` references.

## Architecture

- `ErpMes.Domain` has no external dependencies and no data annotations.
- `ErpMes.Application` uses `IErpMesDbContext` and does not reference EF Core providers or Infrastructure types.
- Controllers stay thin; business logic lives in services implementing `IScopedService`.
- Responses are request/response DTOs — never expose EF entities.

## Data access

- Reads use `AsNoTracking()`; queries are `async` and accept/forward `CancellationToken`.
- Soft delete only; no hard deletes. Unique business-code indexes are filtered with `[IS_DELETED] = 0`.
- Table names keep the `ERP_`/`MES_` prefix and `UPPER_SNAKE_CASE`; C# stays `PascalCase`.
- DbContext operations do not overlap; no hidden `SaveChanges` inside loops.

## Auth and audit

- Endpoints that expose data carry `[HasEntitlement("...")]` with the correct code.
- Protected admin entitlements are never disabled, deleted, or removed from `Admin`.
- The last active administrator cannot be suspended or lose `Admin`.
- Access changes write an `ERP_ACCESS_AUDIT` entry atomically, with actor, target, reason, and JSON diff.
- Edits that accept `ConcurrencyStamp` reject stale values with `409`.

## API and errors

- JSON is `camelCase`; `ProblemDetails` covers every custom exception type.
- Endpoints return `ActionResult<T>` and declare `[ProducesResponseType]`.
- Paging and validation use the shared helpers, not ad-hoc code.

## Tests

- New behavior has a test; DB tests use the SQL Server fixture and reset via Respawn.
- No test is weakened, skipped, or made order-dependent.

Do not fix anything yourself. End with a short PASS/FAIL verdict.

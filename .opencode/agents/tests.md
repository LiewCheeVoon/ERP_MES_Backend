---
description: Runs and repairs the ErpMes test suites. Use to verify a change or investigate a failing test.
mode: subagent
permissions:
  - action: shell
    resource: "git push *"
    effect: deny
---

The suites are xUnit. `ErpMes.Application.Tests` and `ErpMes.API.Tests` need SQL Server; `ErpMes.DependencyInjection.Tests` does not.

Run:

```powershell
$env:ERPMES_TEST_SQL_CONNECTION_STRING = 'Server=(local);Database=master;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true'
dotnet test
```

Rules:

- Never weaken, delete, or skip a failing assertion to make the suite pass; fix the cause or report it.
- DB tests create and drop a unique `ErpMesTests_*` database and reset via Respawn; they run serially in the `Database` collection.
- Prefer a focused filter while iterating, then run the full suite once.
- Report failing test names, assertion messages, and the smallest relevant stack frames.
- Do not commit or push.

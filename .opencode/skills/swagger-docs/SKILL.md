---
name: swagger-docs
description: Document ErpMes endpoints and DTOs for Swagger/OpenAPI using Swashbuckle annotations. Use when adding or changing a controller action or request/response DTO.
---

# Swagger / OpenAPI documentation for ErpMes

Endpoint metadata uses **Swashbuckle annotations** (`Swashbuckle.AspNetCore.Annotations`), enabled by `options.EnableAnnotations()` in `Program.cs`. Controller XML comments are not used. DTO schema descriptions still come from the Application assembly's XML docs (`ErpMes.Application.xml`), included via `IncludeXmlComments`.

## Endpoint checklist

- `[SwaggerTag("...")]` on the controller: what the module does and which entitlements it requires.
- `[SwaggerOperation(Summary = "...", Description = "...")]` on every action: a short title, then behavior, rules, and side effects.
- Keep `[ProducesResponseType]` for status codes and response schemas.
- Use `[SwaggerParameter("...")]` for simple query parameters whose meaning is not obvious.
- Never document the EF entity; document the request/response DTO.
- Use plain text for codes; annotations do not render `<c>`.

```csharp
[HttpGet]
[HasEntitlement(Entitlements.SuppliersRead)]
[SwaggerOperation(
    Summary = "List suppliers",
    Description = "Lists suppliers with paging, a text search, and an optional status filter. "
        + "Requires erp.suppliers.read."
)]
[ProducesResponseType<PagedResult<SupplierListItemDto>>(StatusCodes.Status200OK)]
public async Task<ActionResult<PagedResult<SupplierListItemDto>>> GetSuppliers(
    [FromQuery] SupplierListRequest request,
    CancellationToken cancellationToken)
```

## DTO notes

- The Application project generates XML docs; class properties with `<summary>` become schema descriptions.
- Positional records expose only the record-level `<param>` docs, which Swashbuckle does not map to properties. Convert the record to an explicit class if a field needs a schema description.
- Do not add Swagger attributes to Application DTOs; keep the presentation dependency in `ErpMes.API`.

## Verify

Run the API and fetch `http://localhost:5152/swagger/v1/swagger.json`; confirm each operation has `summary` and `description`, parameters are documented, and schemas are populated. `dotnet build` stays warning-free.

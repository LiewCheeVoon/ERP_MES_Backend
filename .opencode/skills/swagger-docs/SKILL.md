---
name: swagger-docs
description: Document ErpMes endpoints and DTOs for Swagger/OpenAPI. Use when adding or changing a controller action or request/response DTO.
---

# Swagger / OpenAPI documentation for ErpMes

XML generation is enabled for `ErpMes.API` and `ErpMes.Application` (`GenerateDocumentationFile`), with warnings `1573` and `1591` suppressed. `Program.cs` calls `IncludeXmlComments` for every `ErpMes.*.xml` in the output directory, so doc comments flow into `/swagger`.

## Endpoint checklist

- `<summary>` on every controller and action: what it does, who may call it, and the required entitlement.
- `<param>` for every parameter, including `CancellationToken`.
- `<response code="...">` for each documented status, paired with `[ProducesResponseType]`.
- Document the request/response DTO, never the EF entity.
- Use `<c>` around codes and field names so they render as code.

```csharp
/// <summary>
/// Lists suppliers with paging, search, and status filters.
/// Requires <c>erp.suppliers.read</c>.
/// </summary>
/// <param name="request">Filter and paging options.</param>
/// <param name="cancellationToken">Cancellation token.</param>
/// <response code="200">A page of suppliers.</response>
[HasEntitlement("erp.suppliers.read")]
[HttpGet]
[ProducesResponseType(typeof(PagedResult<SupplierListItemDto>), StatusCodes.Status200OK)]
public async Task<ActionResult<PagedResult<SupplierListItemDto>>> Get(
    [FromQuery] SupplierListRequest request,
    CancellationToken cancellationToken)
```

## DTO notes

- Document classes with `<summary>` and each property with `<summary>`.
- Positional records only expose the record-level `<summary>`/`<param>`. The generated properties carry no docs, so per-property descriptions do not appear. Convert the record to an explicit class when a field needs a schema description.

## Verify

Run the API and fetch `http://localhost:5152/swagger/v1/swagger.json`; confirm `summary`, `description`, parameter docs, and schema descriptions are populated. `dotnet build` stays warning-free.

# Bale.Dto — Request/response records and validation resources

These contracts and resources now compile into the `BaleBot` library. Keep the public namespaces and the English and Persian resource names stable.

Owns the HTTP contract: request and response records, plus the `ValidationMessages` resources. The global rules in the
root [AGENTS.md](../../AGENTS.md) always apply.

## Placement

- `ReadinessResponse` is the current operational DTO. The shared validation resources are available in English and Persian.
- Group records by capability. One record per file.
- Validation resources: `ValidationMessages.resx` (default/English), `ValidationMessages.fa.resx` (Persian),
  `ValidationMessages.Designer.cs` (generated accessor, aliased as `R`). Add every new key to **both** `.resx` files.
- No EF Core, no entities, no services, no business logic in this project.

## Records

- Use `record` for every request and response DTO (`public sealed record`).
- Use `required` for non-nullable properties. Never use `= default!`.
- Mapping is manual. Reads map with `Select` projection in the service. **Do not add AutoMapper.**

## Validation (request DTOs only)

- Only **request** DTOs get validation. Response DTOs do not.
- Validate every request property with attributes whose messages come from `ValidationMessages`: set
  `ErrorMessageResourceType = typeof(R)` and `ErrorMessageResourceName`, plus
  `[Display(Name = ..., ResourceType = typeof(R))]` for the field name.
- Query params need validation too, e.g. `[Range(1, int.MaxValue)]` for `page`, `[Range(1, 100)]` for `pageSize`. Group
  them in a query record when there is more than one.
- Business rules that need data (permission or existence) are not attribute validation. The service checks them
  and throws `ValidateException`.

```csharp
public sealed record ReadinessResponse(string Status, string Database);   // response: no validation
```

## Done checklist

- [ ] `sealed record`; `required` instead of `= default!`.
- [ ] Every request property and query param has resource-based validation attributes.
- [ ] New message keys exist in both `ValidationMessages.resx` and `ValidationMessages.fa.resx`.
- [ ] Response records carry no validation; no entities exposed.

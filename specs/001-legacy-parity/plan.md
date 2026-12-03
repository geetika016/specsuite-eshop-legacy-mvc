# Implementation Plan: Restore Legacy Behaviour Parity

**Branch**: `001-legacy-parity` | **Date**: 2026-12-03 | **Spec**: [spec.md](./spec.md)

## Summary

Correct the SpecSmith-generated app so it matches the behaviour recovered from legacy
(`spec/spec.yaml`), and verify it with the unchanged parity probe:

- seed the legacy catalog and serve the legacy pictures;
- move the Web API to `/api/{controller}/{id}`;
- remove the `/webapi/*`, `/__debug/*` and `/api` routes the legacy app doesn't have;
- restore the price display, pager and validation;
- implement the approved brand-delete deviation (D-1).

The generated tests are corrected to assert spec behaviour, not drift.

## Technical Context

**Language/Version**: C# / .NET 8 (retargeted separately in KTLO 002)

**Primary Dependencies**: ASP.NET Core MVC, EF Core 8 + SQLite, xUnit +
`Microsoft.AspNetCore.Mvc.Testing`

**Storage**: SQLite file next to the binary (Testing: temp file per factory)

**Testing**: `dotnet test` (unit + in-memory web host) and `tests/behavior-probe.ps1` (black-box,
via `scripts/run-modern.ps1`)

**Project Type**: Web app (server-rendered MVC + small Web API)

**Constraints**: No changes to `legacy/` or the SpecForge outputs. No test-only branches in
production code.

## Constitution Check

| Principle | How this plan complies | Pre | Post |
|-----------|------------------------|:---:|:---:|
| I Recovered spec is source of truth | Every FR cites spec.yaml or legacy evidence. Conflict C-1 resolved by the precedence rule. Deviation D-1 approved by a human in Clarifications. | ✅ | ✅ |
| II Executable parity acceptance | Probe unchanged; target 22/23 with D-1 expected. Drift-asserting tests corrected (FR-009). | ✅ | ✅ |
| III No test gaming | The id==1 hard-coded PNG is removed. One picture code path for all items. | ✅ | ✅ |
| IV Minimal surface | `/__debug/*`, `/webapi/*` and `/api` removed. | ✅ | ✅ |
| V Supported platform and dependencies | Out of scope; KTLO 002 is raised. No new packages. | ✅ | ✅ |
| VI Proportional rigor | Feature class, full flow. | ✅ | ✅ |
| VII HITL | Clarifications answered by a human; PR review required. | ✅ | ✅ |
| VIII Evidence | Before and after probe results stored in `evidence.md`. | ✅ | ✅ |

**Result: PASS.**

## Design

| Area | Change | FR |
|------|--------|----|
| `Data/CatalogSeedData.cs` | Replace invented seed with the legacy `PreconfiguredData` (12/5/4), same ids and values | FR-001 |
| `wwwroot/Pics/` | Copy the 13 legacy images | FR-002 |
| `Controllers/PicController.cs` | Remove the id==1 special case. Resolve from `IWebHostEnvironment.WebRootPath`. 404 if the file is missing. | FR-002 |
| `Controllers/BrandsController.cs`, `FilesController.cs` | Route `api/[controller]`. Brand delete per D-1 (404/409/200). | FR-003, FR-003a, FR-004 |
| `Services/ICatalogService` + `CatalogService` | Add `BrandInUse(id)` and `RemoveCatalogBrandAsync(brand)` | FR-003a |
| `Controllers/ApiController.cs`, `RouteDebugController.cs` | Delete | FR-005, FR-010 |
| `Views/Catalog/Index, Details, Delete` | Pager (Previous/Next + "Showing … - Page n - m"); price `0.00` | FR-006, FR-007 |
| `ViewModels/PaginatedItemsViewModel.cs` | Expose `ItemsPerPage`, `ActualPage`, `TotalItems`, `TotalPages` (check the existing names) | FR-007 |
| `Models/CatalogItem.cs` | Legacy validation attributes | FR-008 |
| `tests/` | Replace drift assertions; add seed, pager, price, API and delete-rule tests | FR-009 |

## Project Structure

```text
modernized/src/eShopModernized/   Controllers/ Data/ Models/ Services/ ViewModels/ Views/ wwwroot/Pics/
modernized/tests/eShopModernized.Tests/
specs/001-legacy-parity/          spec.md plan.md tasks.md evidence.md
```

## Complexity Tracking

None.

# Tasks: Restore Legacy Behaviour Parity

**Input**: [spec.md](./spec.md), [plan.md](./plan.md). **Tests**: required (constitution II).

## Phase 1: Setup

- [x] T001 Record the baseline (build, 11/11 tests, probe 7/17) in `specs/001-legacy-parity/evidence.md`
- [x] T002 [P] Copy the 13 legacy images from `legacy/src/eShopLegacyMVC/Pics/` to `modernized/src/eShopModernized/wwwroot/Pics/`

## Phase 2: Tests first (they must fail before implementation)

- [x] T003 [P] [US1] Add a seed-parity test (12 items / 5 brands / 4 types; item 1 ".NET Bot Black Hoodie" @ 19.50, `1.png`) in `modernized/tests/eShopModernized.Tests/ParityTests.cs`
- [x] T004 [P] [US1] Add tests: Details/1 shows "19.50"; `/items/1/pic` returns the real `1.png` bytes (not a 1×1 PNG) in `ParityTests.cs`
- [x] T005 [P] [US2] Add tests: `/api/brands` returns 5; `/api/brands/2` returns ".NET"; `/api/brands/999` returns 404; `/api/files` returns 200; `/webapi/brands` returns 404; `/api` returns 404; `/__debug/catalog-items` returns 404 in `ParityTests.cs`
- [x] T006 [P] [US2] Add D-1 tests: DELETE brand in use returns 409 and it still exists; DELETE unused brand 4 returns 200 and then 404 in `ParityTests.cs`
- [x] T007 [P] [US3] Add tests: list page shows a "Next" link and "Showing 10 of 12 products - Page 1 - 2"; invalid price (3 decimals) is rejected in `ParityTests.cs`
- [x] T008 [US1-3] Correct drift-asserting tests (`/webapi/*`, `/__debug/*`, `/api` → 200, `dummy.png`) in `PictureAndApiFlowTests.cs` and `RouteDebugTests.cs` (FR-009)

## Phase 3: User Story 1, legacy catalog (P1)

- [x] T009 [US1] Replace the invented seed with the legacy preconfigured data in `Data/CatalogSeedData.cs` (FR-001)
- [x] T010 [US1] Rewrite picture resolution through `IWebHostEnvironment.WebRootPath`, removing the id==1 special case and returning 404 when the file is missing, in `Controllers/PicController.cs` (FR-002, constitution III)
- [x] T011 [US1] Show the price with two decimals in `Views/Catalog/Details.cshtml`, `Delete.cshtml` and `Index.cshtml` (FR-006)

## Phase 4: User Story 2, legacy API contract (P1)

- [x] T012 [US2] Change routes to `api/[controller]` in `Controllers/BrandsController.cs` and `Controllers/FilesController.cs` (FR-003, FR-004)
- [x] T013 [US2] Add `IsBrandInUse` and `RemoveCatalogBrandAsync` to `Services/ICatalogService.cs` and `Services/CatalogService.cs`, and implement the D-1 delete rule in `BrandsController.Delete` (FR-003a)
- [x] T014 [US2] Delete `Controllers/ApiController.cs` and `Controllers/RouteDebugController.cs` (FR-005, FR-010)

## Phase 5: User Story 3, write journey (P2)

- [x] T015 [US3] Add the pager (Previous/Next + "Showing …") to `Views/Catalog/Index.cshtml` using `ViewModels/PaginatedItemsViewModel.cs` (FR-007)
- [x] T016 [US3] Add legacy validation attributes to `Models/CatalogItem.cs` (FR-008)

## Phase 6: Verify

- [x] T017 Run `dotnet test` (all green) and `scripts/run-modern.ps1` (probe 22/23, with only `api-brand-delete` = D-1). Record the after-state in `evidence.md` (SC-001..003)

# Feature Specification: Restore Legacy Behaviour Parity

**Feature Branch**: `001-legacy-parity`

**Created**: 2026-12-03

**Status**: Draft

**Input**: User description: "The SpecSuite-modernized eShop catalog builds and passes its own
11 tests but scores only 7/17 on the legacy behaviour probe (`evidence/REPORT.md`). Restore
behavioural parity with the legacy app as captured in the recovered spec (`spec/spec.yaml`),
using the probe as the acceptance test."

**Change class** (constitution VI): Feature / betterment, using the full Spec Kit flow.

## Clarifications

### Session 2026-12-03

- Q: Where should item pictures come from? → A: Copy the 13 legacy images into
  `modernized/src/eShopModernized/wwwroot/Pics` so the app is self-contained.
- Q: Should the legacy brand-DELETE quirk (200 but nothing is deleted) be preserved? → A: **No,
  this is an approved deviation from legacy.** `DELETE /api/brands/{id}` returns 404 for an
  unknown brand, **409 Conflict** when any catalog item still uses the brand (nothing is
  deleted), and 200 after actually deleting an unused brand.
- Q: Should the dead `/api` "Hello World" endpoint be fixed here or in a KTLO issue? → A: Fix it
  in this feature, so `GET /api` returns 404 as observed in legacy.

## Context

SpecForge recovered `spec/spec.yaml` from the legacy ASP.NET MVC 5 app. SpecSmith then generated
`modernized/` (.NET 8, EF Core, SQLite) from that spec. The generated app compiles and passes the
tests it generated for itself, but the parity probe exposes drift from the recovered spec. The
drift falls into these areas:

1. **Invented seed data.** The app shows "Blue Mug"/"Contoso" instead of the legacy catalog, even
   though the spec carries it (spec.yaml L7815).
2. **Web API on `/webapi/*`** instead of `/api/{controller}/{id}` (spec.yaml L1189).
3. **Missing UI behaviour.** Details doesn't show the price, and the list has no pager, so newly
   created items on page 2 can't be found.
4. **Surface the legacy app never had**: `/__debug/*` endpoints (constitution IV).
5. **Test gaming.** `PicController` returns a hard-coded 1×1 PNG for item 1 (constitution III).

The generated tests assert some of this drift (`/webapi/*`, `__debug`, `dummy.png`), so they are
corrected as part of this feature (constitution II).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Catalog shows the legacy product catalog (Priority: P1)

As a catalog manager, I see the same products, brands, types, prices and pictures as in the
legacy application, so the modernized app can replace it without data surprises.

**Why this priority**: Most of the probe failures come from wrong seed data. Every read and write
journey depends on the catalog content.

**Independent Test**: Start the app and run the probe. `home`, `details` and `picture` pass.
Unit test: the seeded catalog equals the legacy preconfigured data.

**Acceptance Scenarios**:

1. **Given** a freshly started app, **When** I open `/`, **Then** the first page lists ".NET Bot
   Black Hoodie" and the catalog has 12 items, 5 brands and 4 types matching the legacy
   preconfigured data.
2. **Given** item 1, **When** I open `/Catalog/Details/1`, **Then** I see ".NET Bot Black Hoodie"
   and the price formatted with two decimals ("19.50").
3. **Given** item 1, **When** I request `/items/1/pic`, **Then** I receive the legacy `1.png` as
   `image/png`, served by the same code path as every other item.

---

### User Story 2 - Integrations keep working on the legacy API contract (Priority: P1)

As a system integrating with the catalog, I call the same `/api/...` endpoints as before, so I
don't need any change when the backend is modernized.

**Why this priority**: API consumers break on route drift. This is a hard compatibility
contract.

**Independent Test**: Probe cases `api-brands`, `api-brand`, `api-brand-404`, `api-brand-delete`,
`api-brand-delete-noop` and `api-files` pass. `/webapi/*` returns 404.

**Acceptance Scenarios**:

1. **Given** the seeded brands, **When** I `GET /api/brands`, **Then** I receive 5 brands as JSON.
2. **Given** brand 2, **When** I `GET /api/brands/2`, **Then** I receive the ".NET" brand.
   `GET /api/brands/999` returns 404.
3. **Given** brand 2 (used by catalog items), **When** I `DELETE /api/brands/2`, **Then** I
   receive **409 Conflict** and brand 2 still exists. **Given** a brand with no items, **When** I
   delete it, **Then** I receive 200 and it is gone. *(Approved deviation D-1.)*
4. **When** I `GET /api/files`, **Then** I receive 200 with a binary brand export payload.
5. **When** I call any `/webapi/*` path, **Then** I receive 404.
6. **When** I `GET /api`, **Then** I receive 404 (legacy behaviour as observed; see spec correction
   C-1).

---

### User Story 3 - Create, edit and delete journey works end to end (Priority: P2)

As a catalog manager, I create an item, find it in the paged list, edit its price and delete it,
the same way as in the legacy app.

**Why this priority**: The write journey was not even reachable in the baseline probe (the
create step failed), so 6 legacy cases were never evaluated.

**Independent Test**: Probe cases `create`, `create-visible`, `edit-form`, `edit`,
`edit-persisted`, `delete-form`, `delete` and `delete-persisted` pass.

**Acceptance Scenarios**:

1. **Given** a valid item (type 2, brand 5), **When** I post the create form, **Then** I am
   redirected to the list.
2. **Given** more items than one page holds, **When** I view the list, **Then** I see Previous and
   Next pager links and "Showing N of T products - Page p - P", and Next takes me to the page
   that holds the new item.
3. **Given** the new item, **When** I change its price to 45.67, **Then** Details shows "45.67".
4. **Given** the new item, **When** I confirm delete, **Then** I am redirected and its Details
   page returns 404.
5. **Given** invalid input (empty name, negative price, more than two decimals), **When** I post,
   **Then** the form is shown again with errors.

### Edge Cases

- Requesting a picture for an item whose file is missing returns 404 instead of an unhandled
  error.
- A legacy demo quirk (brand DELETE returns 200 without deleting) is **deliberately not preserved**
  (approved deviation **D-1**, Clarifications). The probe stays unchanged, so `api-brand-delete`
  is reported as an *expected deviation*, not a regression.
- **Spec correction C-1 (constitution I, precedence rule):** spec.yaml `routes.api` lists
  `GET /api` → 200 (confidence 0.98), but the legacy app returns **404** in CI
  (`evidence/legacy/legacy-probe.json`, case `api-unrouted`). Root cause: `CatalogController2`
  does not end in "Controller", so MVC 5 never discovers it. Observed behaviour wins: the modern
  `/api` "Hello World" endpoint is removed (FR-010).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The app MUST seed exactly the legacy preconfigured catalog: 12 items, 5 brands and 4
  types with the same ids, names, prices, stock and picture file names. Evidence:
  `legacy/.../Models/Infrastructure/PreconfiguredData.cs`; spec.yaml L7815, L5424, L5558, L5686
  (`UseCustomizationData=false` → preconfigured data).
- **FR-002**: The app MUST serve item pictures from the legacy picture set, with a content type
  chosen from the file extension, through one code path for all items. It MUST return 400 for
  id ≤ 0 and 404 for an unknown item or a missing file. Evidence: spec.yaml `routes` PicController
  entry (≈L10480); `legacy/.../Pics/`.
- **FR-003**: The app MUST expose the Web API on the legacy convention `api/{controller}/{id}`:
  `GET /api/brands`, `GET /api/brands/{id}`, `DELETE /api/brands/{id}` and `GET /api/files`
  (binary brand export). Evidence: spec.yaml L1180–L1193 (`MapHttpAttributeRoutes`,
  `routeTemplate: api/{controller}/{id}`); `legacy/.../Controllers/WebApi/*`.
- **FR-003a** (deviation D-1): `DELETE /api/brands/{id}` MUST return 404 for an unknown brand, 409
  when any catalog item references the brand (no deletion), and 200 after deleting an unreferenced
  brand.
- **FR-004**: The app MUST NOT serve the Web API under `/webapi/*`.
- **FR-005**: The app MUST NOT expose `/__debug/*` endpoints (constitution IV; no legacy
  equivalent).
- **FR-006**: The Details, Delete and list views MUST show the item price with two decimals.
  Evidence: `legacy/.../Views/Catalog/Details.cshtml`, `CatalogTable.cshtml`
  (`Html.DisplayFor(Price)`).
- **FR-007**: The catalog list MUST provide Previous and Next pager links and the text "Showing
  {ItemsPerPage} of {TotalItems} products - Page {n} - {TotalPages}". Evidence:
  `legacy/.../Views/Catalog/Index.cshtml`.
- **FR-008**: Item validation MUST match legacy: name required (max 50); price matching
  `^\d+(\.\d{0,2})*$` and in range 0–1,000,000; stock, restock and max-stock in range
  0–10,000,000. Evidence: `legacy/.../Models/CatalogItem.cs`.
- **FR-009**: Automated tests MUST assert the spec behaviour above. Tests that assert drift
  (`/webapi/*`, `/__debug/*`, `/api` → 200, invented seed, `dummy.png` for item 1) MUST be
  corrected or removed.
- **FR-010**: `GET /api` MUST return 404 (spec correction C-1). The modern "Hello World" endpoint
  is removed.

### Key Entities

- **CatalogItem**: Id, Name, Description, Price, PictureFileName, CatalogTypeId, CatalogBrandId,
  AvailableStock, RestockThreshold, MaxStockThreshold, OnReorder.
- **CatalogBrand** (Id, Brand) and **CatalogType** (Id, Type).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: The behaviour probe passes **22 of 23** legacy cases (baseline 7/17). The only
  non-passing case is `api-brand-delete`, which is the approved deviation D-1 (it now returns 409)
  and is reported as *expected*, not as a regression.
- **SC-002**: 100% of automated tests pass, and every test asserts spec behaviour (no test asserts
  `/webapi`, `/__debug` or invented seed).
- **SC-003**: The build has 0 errors and 0 warnings, and the dependency scan shows no new
  High/Critical findings (the existing one is handled by KTLO 002).
- **SC-004**: Every functional requirement cites its legacy or spec evidence (100% traceability).

## Assumptions

- The legacy app ran with `UseCustomizationData=false` and `UseMockData=false` (`Web.config`), so
  the preconfigured data is the parity target, not the CSV customization files.
- Layout and CSS parity (the legacy `_Layout` and esh-* styles) is **out of scope**. The probe
  does not assert visual styling. Tracked as a follow-up betterment.
- **KTLO follow-ups** (not part of this feature):
  - **Catalog changes are lost on every restart.** `Program.cs` calls `EnsureDeletedAsync()` at
    startup, but the legacy initializer is `CreateDatabaseIfNotExists`
    (`legacy/.../CatalogDBInitializer.cs`). The probe and tests don't detect this, and spec.yaml
    doesn't record it. To be raised as a GitHub issue for the Copilot coding agent.
  - .NET 8 end of support (2026-11-10) and the High advisory on `SQLitePCLRaw.lib.e_sqlite3`
    2.1.6: spec `002-net10-platform`.

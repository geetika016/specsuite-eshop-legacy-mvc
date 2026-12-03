# Evidence: 001-legacy-parity

Captured 2026-12-03 with `./scripts/run-modern.ps1 -Evidence specs/001-legacy-parity/evidence -Port 5082`.

| Check | Before (SpecSmith output) | After (this feature) |
|---|---|---|
| Build | 0 warnings / 0 errors | 0 warnings / 0 errors |
| Automated tests | 11 / 11 (several asserted drift) | **24 / 24** |
| Legacy behaviour probe | 7 / 17 (write path unreachable) | **22 / 23** |

Raw probe output: [evidence/modern-probe.json](evidence/modern-probe.json).

## The one non-pass is an approved deviation

| Probe case | Legacy | Modern | Decision |
|---|---|---|---|
| `api-brand-delete` | 200, nothing deleted | 409 when the brand is in use | **D-1**, approved in [spec.md](spec.md) (Clarifications). `api-brand-delete-noop` still passes: the brand is not removed. |

## Spec corrections recorded during this feature

| ID | Recovered spec said | Observed legacy behaviour | Resolution |
|---|---|---|---|
| C-1 | `GET /api` → 200 (confidence 0.98) | 404 (`CatalogController2` is never routed) | Follow observed behaviour (constitution v1.1.0 precedence rule) |

## Known follow-ups (KTLO, not in scope here)

- .NET 8 runtime reached end of support on 2026-11-10.
- `SQLitePCLRaw.lib.e_sqlite3` 2.1.6 has a High advisory (GHSA-2m69-gcr7-jv3q).
- `EnsureDeletedAsync` wipes data on every restart; legacy used `CreateDatabaseIfNotExists`.

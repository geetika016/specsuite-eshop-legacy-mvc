# eShop Catalog (Modernized) Constitution

## Core Principles

### I. The Recovered Spec Is the Source of Truth (NON-NEGOTIABLE)

- `spec/spec.yaml` is the behavioural source of truth for the modernized app. SpecForge generated
  it from `legacy/` at upstream commit `63bc9ec`.
- The modernized app MUST match the legacy behaviour captured there: routes, seed data,
  validation, status codes and payloads. The only exception is a feature spec under `specs/` that
  records the deviation and its rationale, approved by a human.
- `legacy/` and the SpecForge outputs (`spec/`, `spec-rerun-2026-12/`, `spec-catalog-journey/`)
  are read-only reference material. Changes go to `modernized/`, `tests/`, `scripts/` and `specs/`.
- Every requirement in a feature spec MUST cite its evidence in `spec/spec.yaml`, as a line or a
  `$ref`, or in `legacy/` as file and symbol.
- **Precedence when sources conflict:** observed legacy behaviour (`evidence/legacy/legacy-probe.json`,
  produced by running the legacy app in CI) outranks a statement in the recovered spec. The
  recovered spec is an AI-generated draft. Each conflict MUST be recorded as a *spec correction*
  in the feature spec, with the evidence and root cause, and approved by a human.

Rationale: SpecSuite recovered the spec from the legacy app. A spec that drifts from the code it
governs is worthless, so the code is corrected to the spec, not the other way round.

### II. Executable Parity Acceptance

- `tests/behavior-probe.ps1` is the black-box parity acceptance test. It runs unchanged against the
  legacy and modernized apps. The parity target is the legacy result (23/23).
- Automated tests MUST be derived from the spec, not from the current code. A test that asserts
  drifted behaviour, such as a route or seed the legacy app does not have, is a defect and MUST
  be corrected in the same change that fixes the behaviour.
- A change MUST NOT reduce the probe pass count or the automated test pass count.

### III. No Test Gaming

- Production code MUST NOT special-case test or probe inputs, such as hard-coded ids or placeholder
  responses that only exist so a check passes.
- Placeholders, if any are needed, MUST be documented in the feature spec and MUST behave the same
  for every input.

### IV. Minimal Exposed Surface

- The app MUST NOT expose endpoints the legacy app did not expose, such as debug endpoints or dead
  controllers, unless a feature spec requires them.
- Diagnostics belong in tests or development-only configuration, never in the production routing
  table.

### V. Supported Platform and Dependencies

- The app MUST run on an in-support .NET release. Long Term Support is preferred.
- The full dependency graph, including transitive packages, MUST have no known High or Critical
  vulnerabilities (`dotnet list package --vulnerable --include-transitive`).
- When the runtime reaches end of support or a High/Critical advisory is published, a KTLO change
  MUST be raised.

### VI. Proportional Rigor by Change Class

Every change is classified and follows the matching path. All paths share the same gates
(Principles II–V and VII).

| Class | Examples | Path |
|-------|----------|------|
| **Feature / betterment** | Restore parity, new capability | Full Spec Kit flow: specify → clarify → plan → tasks → analyze → implement |
| **KTLO: defect** | A single probe failure, a bug | **Spec-light**: a GitHub issue citing the violated spec requirement or probe case, a failing test first, then the fix. Suitable for the Copilot coding agent. |
| **KTLO: platform / dependency** | Runtime end of support, CVE patch | **Spec-light**: a short spec under `specs/` (what changes, why, how it is verified), tasks, then before/after evidence |

Rationale: SDD applies to all work, but the ceremony scales with risk. Small changes are traced
to the spec without rewriting it.

### VII. Human in the Loop

- Humans ratify this constitution, answer clarification questions, approve analysis remediation
  and review every pull request, including pull requests written by agents.
- Agents (Copilot agent mode, Copilot coding agent) MAY draft specs, plans, tasks, code and
  pull requests. They MUST NOT merge, approve their own work or change this constitution.

### VIII. Evidence for Every Change

- Each change MUST record before and after results for build, tests, probe and the vulnerability
  scan. CI publishes them in the job summary, and features also keep them in their spec folder.

## Engineering Constraints

- Stack: ASP.NET Core MVC, EF Core with SQLite, xUnit. The black-box probe needs PowerShell 7.
- Run and verify with `scripts/run-modern.ps1`. CI runs it as `.github/workflows/modern.yml`.
- No secrets in the repository. Toolchain: GitHub, GitHub Copilot (agent mode and coding agent),
  GitHub Actions.

## Development Workflow and Quality Gates

- A feature branch follows the `NNN-short-name` convention, and its PR references the spec or
  issue.
- `/speckit-analyze` MUST report no CRITICAL findings before `/speckit-implement`.
- Merge requires: build with 0 errors, all tests passing, probe pass count not lower than before
  (higher when the change targets parity), no High/Critical vulnerabilities, and an approving
  human review.

## Governance

- This constitution supersedes other practices for this repository. Amendments are made by pull
  request with a rationale and a semantic version bump.
- Reviewers check compliance on every PR. Deviations from Principle I need an explicit,
  human-approved entry in a feature spec.

**Version**: 1.0.0 | **Ratified**: 2026-12-03 | **Last Amended**: 2026-12-03

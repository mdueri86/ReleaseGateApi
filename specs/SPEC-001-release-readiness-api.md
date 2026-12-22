# SPEC-001: Release Readiness Gate API

## 1. Goal
Build a lightweight internal developer-platform REST API in .NET 8 that tracks software release candidates and evaluates whether each release has passed all required quality gates before deployment.

## 2. Architecture & Tech Stack
- **Runtime:** .NET 8 (C#), ASP.NET Core Web API
- **Structure (N-Tier):**
  - `Api` layer: HTTP endpoints, request/response DTOs, input validation, `ProblemDetails` error responses
  - `Domain / Services` layer: release readiness evaluation rules (pure business logic, unit-testable)
  - `Data` layer: EF Core with SQLite (`releasegate.db`) so the app runs and tests cleanly with zero external DB setup
- **Testing:** xUnit (`ReleaseGateApi.Tests`) covering domain rules and API integration tests

## 3. Data Model
- **Release**
  - `Id` (Guid)
  - `ServiceName` (string, required, max 100 chars)
  - `Version` (string, required, e.g. `1.4.2`, max 50 chars)
  - `CommitSha` (string, required, 7–40 hex chars)
  - `Status` (enum: `Pending`, `Ready`, `Blocked`)
  - `CreatedAtUtc` (DateTime)
- **QualityGateCheck**
  - `Id` (Guid)
  - `ReleaseId` (Guid, FK to Release)
  - `GateName` (enum: `UnitTests`, `SecurityScan`, `ManualApproval`)
  - `Passed` (bool)
  - `Details` (string, optional, max 500 chars)
  - `CheckedAtUtc` (DateTime)

## 4. Business Rules (Readiness Evaluation)
- Every new release starts with `Status = Pending`.
- The three required gates are `UnitTests`, `SecurityScan`, and `ManualApproval`.
- If a gate is checked more than once, the **latest check** for that `GateName` determines its current state.
- Release `Status` is recalculated automatically whenever a check is recorded:
  - `Blocked` if **any** required gate's latest check has `Passed = false`.
  - `Ready` if **all three** required gates have a latest check with `Passed = true`.
  - `Pending` otherwise (one or more required gates not yet recorded, and none failed).

## 5. API Endpoints
- `POST /api/releases` — Create a new release candidate (`201 Created` with Location header)
- `GET /api/releases` — List releases, with optional `?serviceName=` filter (`200 OK`)
- `GET /api/releases/{id}` — Get a release and its recorded gate checks (`200 OK` or `404 Not Found`)
- `POST /api/releases/{id}/checks` — Record a quality gate check and return the updated release (`200 OK` or `404 Not Found`)
- `GET /health/live` — Liveness probe (`200 OK`)
- `GET /health/ready` — Readiness probe verifying SQLite database connectivity (`200 OK` or `503 Service Unavailable`)

## 6. Non-Functional Requirements
- Structured logging via `ILogger` using named message templates (e.g., `ReleaseId`, `ServiceName`, `GateName`); never log secrets.
- Validation failures and missing resources return standard RFC 7807 `ProblemDetails` (`400` / `404`).
- No hardcoded secrets or credentials anywhere in code or config.

## 7. Acceptance Criteria
1. Creating a valid release returns `201 Created` with `Status = Pending`.
2. Invalid inputs (missing `ServiceName`, bad `CommitSha`, invalid `GateName`) return `400 Bad Request` (`ProblemDetails`).
3. Recording passing checks for `UnitTests`, `SecurityScan`, and `ManualApproval` transitions `Status` to `Ready`.
4. Recording a failing check for any gate transitions `Status` to `Blocked`, even if other gates passed.
5. Re-running a failed gate with `Passed = true` updates the latest state and recalculates `Status` accurately.
6. Requesting or updating an unknown `ReleaseId` returns `404 Not Found`.
7. `/health/live` and `/health/ready` both return `200 OK` when healthy.

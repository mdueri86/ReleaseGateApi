# AGENTS.md — ReleaseGateApi Engineering Standards

## Architecture & Layering
- Target **.NET 8** (C#) with an n-tier layout:
  - `Api`: HTTP endpoints/controllers, request/response DTOs, input validation.
  - `Domain`: Entities, enums, and pure business logic (e.g., readiness evaluation rules) with zero web or database dependencies.
  - `Data`: EF Core DbContext and repositories using SQLite (`releasegate.db`).
- Keep business rules out of controllers/endpoints so they are directly unit-testable.

## Error Handling & Observability
- Return RFC 7807 `ProblemDetails` for all `400` and `404` responses.
- Use `ILogger<T>` with **structured named templates** (e.g., `logger.LogInformation("Recorded gate {GateName} for release {ReleaseId}", ...)`). Never use string interpolation inside log calls.
- Never log secrets, tokens, or connection strings.

## Security & DevSecOps
- Never hardcode secrets, API keys, or credentials in source code or `appsettings.json`.
- Validate all external inputs strictly (lengths, required fields, valid enum values, hex CommitSha format).
- Use EF Core parameterized queries; never concatenate user input into SQL.

## Testing & Quality Gates
- Place all tests in `ReleaseGateApi.Tests` using **xUnit**.
- Every business rule and every numbered Acceptance Criterion in a spec must be covered by automated tests (unit tests for `Domain`, integration tests for HTTP endpoints and health probes).
- Always run `dotnet build` and `dotnet test` and verify all tests pass before finishing a task.

## Spec Discipline
- Specs under `specs/` are the contract. Never modify a spec to make failing code pass—if a spec is ambiguous, stop and ask the engineer.

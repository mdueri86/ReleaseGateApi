---
name: implement-spec
description: Implement a feature from a Markdown specification in specs/ with n-tier C# code, xUnit tests, and verification.
---

# Implement Spec Playbook

When asked to implement a spec file (e.g., `specs/SPEC-001-*.md`):

1. **Read the Contract:** Read `AGENTS.md` and the target spec file in full. List every numbered Acceptance Criterion before writing code.
2. **Surface Ambiguities First:** If anything in the spec is unclear or conflicting, ask the engineer before coding.
3. **Plan the Changes:** Outline the files to create or modify across `Domain`, `Data`, `Api`, and `ReleaseGateApi.Tests`.
4. **Implement & Test:**
   - Build the domain model and pure business logic first, with unit tests.
   - Add the EF Core SQLite persistence layer and API endpoints with validation, structured logging, and `ProblemDetails`.
   - Add API integration tests covering every Acceptance Criterion, including `/health/live` and `/health/ready`.
5. **Verify Before Reporting Done:**
   - Run `dotnet build --configuration Release` and `dotnet test --configuration Release`.
   - Confirm no secrets or unused files were introduced.
   - Provide a PR-ready summary mapping each Acceptance Criterion to the test that verifies it.

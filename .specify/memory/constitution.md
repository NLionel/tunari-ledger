# Tunari Ledger Constitution

## Core Principles

### I. Money Is Exact and Deterministic (NON-NEGOTIABLE)

- Balances, totals and conversions MUST be computed by deterministic code covered by tests.
- Monetary amounts MUST use `decimal` plus a currency code. `float` and `double` are forbidden.
- Amounts with more than 2 decimal places MUST be rejected, never silently rounded.
- Amounts in different currencies MUST NOT be added without an explicit, user-supplied rate.
  USD, USDT and USDC are different currencies.
- Account balances MUST be derived from the opening balance and its transactions. They MUST NOT be
  edited directly; differences are corrected with a confirmed transaction.

**Rationale**: the app is only useful if its balances match reality to the cent.

### II. AI Is Optional and Never Decides (NON-NEGOTIABLE)

- Every non-AI feature MUST work with AI disabled.
- AI MUST NOT compute balances, totals or conversions.
- AI output is a proposal. No AI-suggested transaction is saved without explicit user approval.
- Before any AI call, the UI MUST state which data leaves the app and which provider receives it.

**Rationale**: model output is probabilistic; financial records are not.

### III. No Real Data Outside the Owner's Instance (NON-NEGOTIABLE)

- Real statements, balances, credentials and keys MUST NOT appear in the repository, tests, issues,
  screenshots or prompts used during development. Use fictional data only.
- Logs and error responses MUST NOT contain passwords, tokens or cookies.

**Rationale**: this is a public repository about private finances.

### IV. Data Is Isolated per User (NON-NEGOTIABLE)

- Every query on user-owned data MUST be filtered by `OwnerId`.
- Every write MUST verify that the referenced account, and any other referenced resource, belongs
  to the current user.
- A resource owned by someone else MUST return 404, exactly as if it did not exist.
- Every endpoint that reads or writes user-owned data MUST have an integration test with two users.

**Rationale**: isolation is cheap to build from day one and expensive to retrofit.

### V. Authentication Stays Replaceable

- Domain and application code MUST depend only on `ICurrentUser`. ASP.NET Core Identity types stay
  in infrastructure, and an architecture test MUST enforce this.
- `OwnerId` MUST be an application-owned GUID, never an external provider's identifier.
- The browser session MUST be the application's own `HttpOnly` cookie on the same origin.
  Authentication tokens MUST NOT be exposed to browser code. The anti-forgery token is not an
  authentication token.
- Authentication MUST NOT require a cloud service.

**Rationale**: changing how users sign in must not affect business features.

### VI. Simplicity First

- The system is a modular monolith. Microservices, message queues and Kubernetes are forbidden
  until an approved spec demonstrates the need.
- Abstractions MUST serve a current requirement, not a hypothetical one.
- Every new dependency MUST have its license checked at the official source before it is added.

**Rationale**: one developer maintains this in limited time.

### VII. Acceptance Criteria Are Proven

- Every acceptance criterion MUST end in an automated test or a written manual step.
- Integration tests MUST run against real PostgreSQL through Testcontainers, not an in-memory
  substitute.
- Tests MUST NOT depend on a locally installed database or on execution order.

**Rationale**: a criterion nobody can check is an opinion.

## Technical Constraints

- **Backend**: .NET 10, ASP.NET Core Minimal API, EF Core, PostgreSQL.
- **Frontend**: Angular with standalone components and signals, Tailwind, Angular Material/CDK,
  ECharts.
- **Architecture**: lightweight Clean Architecture; commands and queries with in-house handlers.
- **Tests**: xUnit, Testcontainers, Vitest and Playwright.
- **Delivery**: Docker Compose and GitHub Actions.
- **Language**: code, specs, commits, issues and README are written in English.

Changing an item in this list requires an ADR in `docs/adr/` and an amendment to this document.

## Development Workflow

1. Work follows Specify, Clarify, Plan, Tasks, Implement and Close, in that order.
2. Feature code MUST NOT be written before its spec is approved by the project owner. Throwaway
   prototypes are allowed if labeled as such, and MUST NOT be merged.
3. Planning MUST NOT start while the spec has open questions.
4. Only one spec is active at a time. `main` is the only long-lived branch and MUST always be
   releasable.
   - Every change reaches `main` through a pull request with green CI. Direct pushes and force
     pushes to `main` are forbidden; the initial repository commit is the only exception.
   - Each spec has one short-lived branch and one pull request. Fixes, documentation and dependency
     updates use their own short-lived branches.
   - Releases are tags on `main`.
5. A spec longer than 2 pages MUST be split. `tasks.md` MUST be reviewed before implementation.
6. Work outside the active spec goes to that spec, a new spec or the backlog, by explicit decision.
7. Architecture decisions are recorded as short ADRs in `docs/adr/`.

A spec is **done** when:

- its acceptance criteria are met and CI is green;
- the app starts with `docker compose up` from a clean clone;
- the README and the spec describe what was actually built;
- the commits contain no secrets and no real data.

## Governance

- This constitution takes precedence over specs, plans and tasks. A conflict is resolved by
  changing the lower document or by amending this one, never by ignoring it.
- Amendments are made in a pull request that states the reason and the effect on existing specs,
  and require the project owner's approval.
- Versioning is semantic: MAJOR for removing or redefining a principle, MINOR for adding a
  principle or section, PATCH for clarifications.
- Every plan MUST include a check against these principles, and every pull request MUST confirm
  compliance. Exceptions to principles V to VII MUST be justified in the plan. Principles I to IV
  admit no exceptions.

**Version**: 1.1.0 | **Ratified**: 2026-12-30 | **Last Amended**: 2027-01-01

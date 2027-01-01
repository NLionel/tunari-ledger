# Tasks: 000 Foundations

**Status**: Approved (2027-01-01) | **Date**: 2026-12-30 | **Branch**: `000-foundations`
**Input**: `spec.md` and `plan.md` in `specs/000-foundations/` | **Constitution**: 1.0.0, amended to 1.1.0 by T006

T001 to T006 are done; nothing else has been run. Versions, contracts and security settings are in `plan.md` and are not repeated. "Plan §n" means section n of that file.

## Working rules

- Format: `- [ ] ID [P?] [Story?] Description`. `[P]` means it can run in parallel with its neighbors.
- Each task is one commit that includes its test. A task is checked only when its **Proof** passes.
- "Covers" lists acceptance criteria (AC) from the spec. "(part)" means a later task completes it.
- Stop at every checkpoint for owner review.
- If a proof contradicts the plan, stop and change the plan first.

Decisions confirmed by the owner for this list (2026-12-30):

- The initial commit on `main` holds only Spec Kit, constitution 1.0.0, license, short README and Git files. Spec, plan and tasks enter through this branch.
- The checks in plan §13 run in a throwaway prototype outside the repository.
- `main` requires the `backend`, `frontend` and `e2e` checks from the first day.
- The password-list generator is a single-file C# app.

## Phase 1: Proofs (throwaway, never merged)

Work in a folder outside the repository, labeled as a prototype. Only the results enter the repository, in T005.

- [x] T001 [P] Prove the test stack, the controlled clock and the identical 401 responses (plan §13, checks 2, 3 and 5)
  - **Proof**: `dotnet test` on .NET 10 passes with xUnit 4.0.4 and Testcontainers 4.17.0; moving `FakeTimeProvider` expires the cookie and triggers stamp validation; the three failures in R9 match byte by byte. Restore confirms the NuGet versions in plan §2.
  - **Covers**: prepares AC 6, 7, 10, 11 | **Depends on**: none
- [x] T002 [P] Prove the cookies on `http://localhost` (plan §13, check 1)
  - **Proof**: the anti-forgery service does not throw over HTTP, every cookie carries `Secure`, and Chromium and Firefox send them back.
  - **Covers**: prepares AC 12, 17 | **Depends on**: none
- [x] T003 [P] Prove the containers on Docker Desktop for Windows (plan §13, checks 4 and 7)
  - **Proof**: the non-root user writes to a new keys volume on first start; the client IP seen by the app is written down.
  - **Covers**: prepares AC 2, 9 | **Depends on**: none
- [x] T004 [P] Prove Transloco 8.4.1 with Angular 22 (plan §13, check 6)
  - **Proof**: `npm install` reports no peer conflict, the production build passes, and one Vitest test renders a translated text.
  - **Covers**: prepares AC 14 | **Depends on**: none
- [x] T005 Record the seven results, with date and versions, in `specs/000-foundations/plan.md` §13
  - **Proof**: manual. Each check reads "passed" or "failed" with its evidence. A failure has an owner-approved plan change before T006.
  - **Covers**: none | **Depends on**: T001, T002, T003, T004

**Checkpoint 1**: the plan rests on executed evidence. Delete the prototype.

## Phase 2: Setup

- [x] T006 Amend `.specify/memory/constitution.md` to 1.1.0 with the two changes in plan §11, and write `docs/adr/0005-playwright-and-vitest.md`
  - **Proof**: manual. The diff contains only those two changes, the version and the amendment date.
  - **Covers**: none | **Depends on**: T005
- [ ] T007 Create `TunariLedger.slnx`, the four projects in `src/`, the test projects in `tests/`, and pinned versions in `global.json`, `Directory.Build.props` and `Directory.Packages.props`
  - Includes `ICurrentUser` in `src/TunariLedger.Application/`.
  - **Proof**: `tests/TunariLedger.UnitTests/ArchitectureTests.cs` passes for Domain and Application, and the same check fails against Infrastructure.
  - **Covers**: AC 16 | **Depends on**: T005
- [ ] T008 [P] Create the Angular app in `web/` with Tailwind, Material, Transloco, Vitest and `web/public/i18n/en.json`, and write `docs/adr/0004-transloco.md`
  - System fonts and local SVG icons only.
  - **Proof**: production build and one Vitest test that reads its text from `en.json`.
  - **Covers**: AC 14 (part) | **Depends on**: T006
- [ ] T009 Add the `backend` and `frontend` jobs to `.github/workflows/ci.yml`, add `.github/pull_request_template.md`, and open the draft pull request
  - Actions pinned by commit SHA, read-only permissions, no path filters and no job-level `if`. The template asks for constitution compliance. The pull request states the reason for the amendment.
  - **Proof**: both jobs are green on the draft pull request, and merging is still blocked because `e2e` is missing.
  - **Covers**: AC 18 (part) | **Depends on**: T007, T008

**Checkpoint 2**: every following commit is verified by CI.

## Phase 3: Foundational

- [ ] T010 Add `AppDbContext`, `AppUser`, the initial migration and the `migrate` verb, plus the PostgreSQL fixture in `tests/TunariLedger.IntegrationTests/`
  - Code in `src/TunariLedger.Infrastructure/Persistence/`; schema in plan §4.
  - **Proof**: integration tests migrate an empty database, run `migrate` twice without error, check the unique email index, and show that two test classes do not share data.
  - **Covers**: supports AC 1, 3 | **Depends on**: T007
- [ ] T011 Build the HTTP pipeline in `src/TunariLedger.Api/`: error contract, error codes, forwarded headers, HTTPS guard, cookie policy, static files and SPA fallback (plan §5 and §6)
  - **Proof**: integration tests: plain HTTP on another host is rejected; forwarded headers count only from a trusted proxy; an unknown `/api` route returns a 404 problem; a 500 has no details. A unit test finds every error code in `en.json`.
  - **Covers**: R2; AC 14, 15 (part) | **Depends on**: T008, T010
- [ ] T012 [P] Add the security event writer in `src/TunariLedger.Infrastructure/Security/`, with stdout, table and 180-day deletion, and write `docs/adr/0003-security-events.md`
  - **Proof**: integration tests with the fake clock: an event reaches both destinations; the next insert deletes older events; a failed insert does not break a web request.
  - **Covers**: AC 15 (part) | **Depends on**: T010

## Phase 4: User story 1, start with one command

- [ ] T013 [US1] Write `Dockerfile`, `.dockerignore`, `compose.yaml` and `compose.dev.yaml`, and `docs/adr/0002-one-shot-migrations.md` (plan §9)
  - The image includes the `tunari-ledger` wrapper.
  - **Proof**: manual on Windows. From a clean clone, `docker compose up` opens the SPA at `http://localhost:8080`, `migrate` exits with 0, and a forced migration failure keeps `app` stopped.
  - **Covers**: AC 1 (part) | **Depends on**: T011
- [ ] T014 [US1] Add the `e2e` job, the Playwright project in `tests/e2e/` and the slow-database override in `tests/compose/`
  - **Proof**: the job is green on Chromium and Firefox with the database delayed 20 seconds; every published port binds to 127.0.0.1; `index.html` and `en.json` are served with `no-cache`.
  - **Covers**: AC 1 (part) | **Depends on**: T009, T013

**Checkpoint 3**: all three required checks exist and the empty app starts from a clean clone.

## Phase 5: User story 2, users from the console

- [ ] T015 [US2] Add the password policy and password hashing in `src/TunariLedger.Infrastructure/Security/`, the generator in `tools/password-list.cs`, its embedded output and `THIRD-PARTY-NOTICES.md` (plan §6 and §7)
  - **Proof**: unit boundary table with 14, 15, 128 and 129 characters, a listed value, email, app-name variants and a lowercase phrase; NFC and decomposed forms are equivalent. Running the generator twice gives the same file, with no readable passwords. A stored hash decodes to PBKDF2-HMAC-SHA512 with 220,000 iterations, and a password hashed in NFC verifies when typed in decomposed form.
  - **Covers**: AC 4 | **Depends on**: T010
- [ ] T016 [US2] Add `users create` and `users reset-password` in `src/TunariLedger.Api/Commands/`, and the terminal driver in `tests/compose/`
  - **Proof**: unit tests for arguments and exit codes. Integration tests: second user; duplicate email with different case, unknown user and `--password` fail and change nothing; equal passwords are stored differently; events are written. The `e2e` job creates a user through the hidden prompt.
  - **Covers**: AC 3, 5; AC 1, 6, 15 (part) | **Depends on**: T012, T014, T015

## Phase 6: User story 3, sign in and stay signed in

- [ ] T017 [US3] Add `me`, `login`, the anti-forgery middleware and the session cookie in `src/TunariLedger.Api/Auth/`, and write `docs/adr/0001-cookie-session.md`
  - **Proof**: integration tests: the three failures return identical status, content type and body; a login without a token fails; cookie attributes match plan §6 over HTTPS and `http://localhost`; `me` returns only its own user.
  - **Covers**: AC 7; AC 11, 12, 19 (part) | **Depends on**: T016
- [ ] T018 [US3] Add lockout and the sign-in rate limit
  - **Proof**: integration tests: the fifth failure locks, the correct password fails, `LockoutEnd` does not move, and access returns once it is in the past. The eleventh attempt returns 429, another IP is not limited, and a forged header does not help. Repeated 429s store about one row per IP per minute.
  - **Covers**: AC 8, 9 | **Depends on**: T017
- [ ] T019 [US3] Set session lifetime and stamp validation, and complete the reset behavior
  - **Proof**: integration tests with the fake clock: used on day 13, valid on day 26; unused for 14 days and 5 minutes, 401. After a reset, a locked account signs in with the new password, the old one fails, and the earlier session ends just after 5 minutes.
  - **Covers**: AC 6, 10 | **Depends on**: T018
- [ ] T020 [US3] Build the sign-in page, empty protected home page, route guard, `returnUrl` validation and HTTP interceptors in `web/src/app/core/` and `web/src/app/features/`
  - **Proof**: Vitest for `returnUrl` (external, `//host`, backslash, `/api`), the guard and the single anti-forgery retry. Playwright: a console-created user opens `/?probe=1`, signs in and returns to that exact URL; an external target goes home; the session survives `down` and `up` without `-v`.
  - **Covers**: AC 1, 2, 13 | **Depends on**: T017

**Checkpoint 4**: a user created from the console signs in and stays signed in.

## Phase 7: User story 4, sign out

- [ ] T021 [US4] Add `logout` and `logout-all` in `src/TunariLedger.Api/Auth/`
  - **Proof**: integration tests with the fake clock, two users and two sessions each: `me` is checked for all four before and after 5 minutes, for both options. Every state-changing `/api` endpoint in the route table fails without a token.
  - **Covers**: AC 11, 12 | **Depends on**: T019
- [ ] T022 [US4] Build the toolbar and user menu in `web/src/app/shell/`
  - **Proof**: Playwright: both sign-out options work from the menu, also at 360 px. With the pseudo-language, all visible text, titles and labels carry the markers, except the user's email.
  - **Covers**: AC 14; AC 17 (part) | **Depends on**: T020, T021

## Phase 8: User story 5, verified changes

- [ ] T023 [US5] Write `CONTRIBUTING.md` with the Git workflow, and prove the protection of `main`
  - **Proof**: manual, attached to the pull request. A commit that breaks a test blocks merging; a direct push to `main` is rejected. Revert the breaking commit.
  - **Covers**: AC 18; AC 19 (part) | **Depends on**: T014

## Phase 9: Close

- [ ] T024 Add the full log and leak test in `tests/TunariLedger.IntegrationTests/`
  - **Proof**: the test triggers every event in R18, checks table and stdout, and finds no test password, token, cookie or unknown email in captured logs and error bodies.
  - **Covers**: AC 15 | **Depends on**: T021
- [ ] T025 Complete `README.md`, run the manual checklist, reconcile `spec.md` and `plan.md` with what was built, and mark the pull request ready
  - The README covers start, users, data and volumes, environment variables, the shared local IP and the HTTPS rule.
  - **Proof**: manual, attached to the pull request. The README is followed literally from a clean clone; Chrome, Edge and Firefox pass on localhost and at 360 px; the repository has README, `CONTRIBUTING.md`, MIT license and ADR 0001; the diff has no secrets or real data; the three checks are green.
  - **Covers**: AC 17, 19 | **Depends on**: T022, T023, T024

## Order

```text
T001-T004 → T005 → T006 → T008 ─┐
                 └→ T007 ───────┴→ T009
T007 → T010 → T011 (also T008) → T013 → T014 (also T009)
T010 → T012, T015
T012 + T014 + T015 → T016 → T017 → T018 → T019 → T021 → T024
                             └→ T020 ─┐             │
                                      └→ T022 ←─────┘
T014 → T023
T022 + T023 + T024 → T025
```

By default, work in numeric order. `[P]` only marks what may be reordered.

## Coverage

| AC | Completed by | AC | Completed by | AC | Completed by |
|---|---|---|---|---|---|
| 1 | T020 | 8 | T018 | 15 | T024 |
| 2 | T020 | 9 | T018 | 16 | T007 |
| 3 | T016 | 10 | T019 | 17 | T025 |
| 4 | T015 | 11 | T021 | 18 | T023 |
| 5 | T016 | 12 | T021 | 19 | T025 |
| 6 | T019 | 13 | T020 | | |
| 7 | T017 | 14 | T022 | | |

| ADR | Task | ADR | Task |
|---|---|---|---|
| 0001 Cookie session | T017 | 0004 Transloco | T008 |
| 0002 One-shot migrations | T013 | 0005 Playwright and Vitest, with amendment 1.1.0 | T006 |
| 0003 Security events | T012 | | |


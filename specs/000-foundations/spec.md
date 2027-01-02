# Spec 000: Foundations

**Status**: Approved (2026-12-30) | **Date**: 2026-12-30 | **Branch**: `000-foundations`

**Purpose**: a running, tested and secure base for spec 001.

**Out of scope**: business features and their owner filter (001), amount and date formats (001), public deployment, phone access, self-registration, email, password change in the UI, passkeys, external sign-in, a second language.

## User stories

1. As a developer, I start the app from a clean clone with one command, to evaluate it.
2. As the owner, I create users and reset passwords from the console, so the web exposes neither.
3. As a user, I stay signed in while I keep using the app, so recording expenses is easy.
4. As a user, I sign out of one or all browsers, in case a device or session is stolen.
5. As the maintainer, I see every change verified before it reaches `main`.

## Rules

**Startup**

- R1. `docker compose up` needs no file created or edited. Built-in values are fictional, for development only, and replaceable by environment variables.
- R2. Ports are published on localhost only. Any use beyond localhost requires HTTPS.
- R3. Users and sessions survive recreating the containers, but not deleting the volumes. The README says so.

**Users and passwords**

- R4. Only a console command creates users or resets passwords. There is no default user. Several users may exist, with unique, unverified emails (case ignored).
- R5. The command prompts for the password without showing it and never takes it as an argument. If it fails, it says why and changes nothing.
- R6. Passwords have 15 to 128 characters of any kind, with no required mix. They are rejected, with the reason, if they contain the user's email or the app name, or are in a local list of common or leaked passwords.
- R7. Passwords are stored only as salted hashes.
- R8. A reset removes any lockout and ends that user's sessions within 5 minutes.

**Sign-in and sessions**

- R9. Unknown email, wrong password and locked account get the same 401 and message: "Check your credentials or try again later".
- R10. Five consecutive failures lock the account for 15 minutes. Attempts during a lockout do not extend it.
- R11. Each IP address gets 10 sign-in attempts per minute, then 429.
- R12. A session expires after 14 days without use (tolerance: 5 minutes). It survives closing the browser and has no maximum lifetime.
- R13. "Sign out" ends the session in this browser. "Sign out everywhere" ends it immediately and the user's other sessions within 5 minutes.
- R14. Browser scripts cannot read the session. Requests that change state, including sign-in, require a valid anti-forgery token.

**Shell, log and boundary**

- R15. The shell has a sign-in page, an empty home page and a user menu with both sign-out options, usable at 360 px width. No links to future features.
- R16. Without a valid session, the user goes to sign-in and then back to the requested page, only if it belongs to this app.
- R17. Visible text is never hard-coded, and the API returns error codes that the UI translates. Only English is delivered.
- R18. The app logs successful and failed sign-ins, lockouts, 429s, "sign out everywhere", user creation and resets, with time and, when known, IP address and user ID.
- R19. Logs and errors never contain passwords, tokens or cookies. An email that matches no user is not logged, because it may be a mistyped password.
- R20. Business code knows only the current user's `OwnerId`, a GUID owned by the app, not the authentication technology.

**Accepted risk**: "Sign out" does not invalidate a copied session cookie. "Sign out everywhere" does.

## Acceptance criteria

**Automated in CI**

1. From a clean checkout, the app starts even if the database is slow, listens on localhost only, and a user created from the console signs in. (R1, R2, R4)
2. A session stays valid after recreating the containers. (R3)
3. The command creates a second user and rejects a duplicate email, an unknown user on reset, and a password argument. (R4, R5)
4. Passwords of 14 or 129 characters, listed, or containing the email or app name are rejected. A 15-character lowercase phrase is accepted. (R6)
5. Two users with the same password have different stored values, neither being the password. (R7)
6. A reset unlocks the account, invalidates the old password and ends its sessions in time. (R8)
7. The three failures in R9 return identical status and body.
8. The fifth failure locks the account; the correct password fails until 15 minutes pass. (R10)
9. The eleventh attempt in a minute returns 429. (R11)
10. With a controlled clock, a session used on day 13 is valid on day 26; one unused for 14 days and 5 minutes is not. (R12)
11. With two users and two sessions each, both sign-out options end exactly the sessions in R13, and each session returns only its own user.
12. State-changing requests without an anti-forgery token fail. The cookie is `HttpOnly`, `Secure` and `SameSite=Strict`. (R14)
13. A protected page leads to sign-in and back; an external return target is ignored. (R16)
14. A test-only pseudo-language replaces all visible text without changing any screen. (R17)
15. Every event in R18 is logged, and no test password, token or cookie appears in logs or errors. (R19)
16. The build fails if business code references the authentication technology. (R20)

**Manual, recorded in the pull request**

17. The shell works on localhost in Chrome, Edge and Firefox, and at 360 px. (R15)
18. GitHub blocks merging with a failing check and pushing directly to `main`.
19. The public repository, created after the name check (domain, TMview), has a README, `CONTRIBUTING.md` with the Git workflow, the MIT license and the cookie-session ADR.


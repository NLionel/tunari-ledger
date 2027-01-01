# ADR 0005: Playwright and Vitest

**Status**: Accepted | **Date**: 2027-01-01 | **Spec**: 000 Foundations

## Context

Constitution 1.0.0 lists only xUnit and Testcontainers as test tools. They cover the .NET code and
PostgreSQL, but not the Angular code or the behavior of a real browser.

Spec 000 needs both. `returnUrl` validation, the route guard and the HTTP interceptors are browser
code. Starting from a clean clone, keeping the session after a restart, returning to the requested
page and finding untranslated text can only be proven in a browser against the running app.

## Decision

- **Vitest** runs the Angular unit tests, in Node.js with jsdom.
- **Playwright Test** runs the end-to-end tests against Docker Compose, on Chromium and Firefox.
- xUnit and Testcontainers stay as they are. A rule that the API can prove is tested there, not in
  the browser.
- Both tools are used only for development and CI. Neither ships in the application image.
- Exact versions are pinned in `package-lock.json`. Vitest and jsdom are MIT; Playwright is
  Apache-2.0.

## Alternatives considered

- **Karma and Jasmine**: still accepted by the Angular CLI, but Vitest is
  [its default runner](https://angular.dev/cli/test).
- **Manual browser checks only**: they cannot block a merge. They remain for installed Chrome, Edge
  and Firefox, which CI does not cover.

## Consequences

- CI gains two required checks, `frontend` and `e2e`. The second is slower, because it builds and
  starts the whole app.
- jsdom is not a real browser. Cookies, navigation and layout are proven only with Playwright.
- Playwright traces may contain session cookies. They use fictional users, are uploaded only when a
  test fails, and are kept for 7 days.
- Safari is not covered.

## Constitution amendment 1.1.0

- **Technical Constraints**: adds Vitest and Playwright to the test tools.
- **Principle V**: states that the anti-forgery token is not an authentication token. Angular must
  read it to send it back in a header, and it is useless without its `HttpOnly` cookie. This
  clarifies the rule and does not relax it.

No existing spec changes because of this amendment.

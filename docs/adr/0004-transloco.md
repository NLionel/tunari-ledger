# ADR 0004: Transloco for globalization

**Status**: Accepted | **Date**: 2027-01-01 | **Spec**: 000 Foundations

## Context

Spec 000 requires that visible text is never hard-coded and that the UI translates the error codes
returned by the API. Version 1.0 ships only English, but adding a language later must not require
changing the screens.

Spec 001 keeps amount and date formats independent of the language, so the translation tool must not
tie them together.

## Decision

Use **Transloco** 8.4.1 (MIT).

- Translations are keys in `web/public/i18n/en.json`, loaded at run time from the same origin.
- An API error code maps directly to the key `errors.{code}`.
- Only `en.json` ships. The pseudo-language used to find untranslated text exists only in the
  Playwright tests.
- Component tests load the real `en.json` and fail when a key is missing.

## Alternatives considered

- **`@angular/localize`**: maintained by the Angular team, and a missing translation can fail the
  build. It produces
  [one copy of the app per locale](https://github.com/angular/angular/blob/main/adev/src/content/guide/i18n/merge.md),
  needs a page load to change language, and needs a hand-written map for API error codes.
- **ngx-translate**: would also work, with a similar model and license. Transloco is preferred for
  its scopes, which can load translations per feature when the app grows.

## Consequences

- There is one build and one deployment for all languages.
- The app depends on a third-party library at run time. Transloco 8.4.1 itself depends on a beta
  package, `@jsverse/utils` 1.0.0-beta.5.
- A misspelled key does not fail the build; the page shows the key. Only tests catch it, so text in a
  component without a test is not protected until the end-to-end tests cover it.
- The first visit makes one extra request, for `en.json`. It is served with `no-cache`, so a new
  version does not show old texts.

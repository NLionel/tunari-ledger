# Implementation Plan: 000 Foundations

**Status**: Approved (2026-12-30) | **Date**: 2026-12-30 | **Branch**: `000-foundations`
**Spec**: `spec.md` | **Constitution**: 1.0.0, with an approved amendment to 1.1.0 (section 11)

**Evidence**: "verified" means read in official source code or documentation on 2026-12-30. The seven points in section 13 were run in a throwaway prototype on 2027-01-01. Everything else has not been compiled, run or tested.

## 1. Summary

One ASP.NET Core application serves the Angular build at `/` and the API at `/api`. PostgreSQL stores users and security events. Docker Compose starts three services from a clean clone: `db`, a one-shot `migrate`, and `app`. The app image also contains the user administration command.

Decisions confirmed by the owner for this plan (2026-12-30):

- Security events go to a PostgreSQL table and to stdout.
- Playwright and Vitest are added, with an ADR and a constitution amendment.
- Migrations run in a one-shot `migrate` service.
- The common-password list is committed as SHA-256 hashes, not as text.

## 2. Versions and licenses

| Component | Version | License | Source |
|---|---|---|---|
| .NET / ASP.NET Core | 10.0.16 (LTS, supported to 2028-11-14) | MIT | [release index](https://github.com/dotnet/core/blob/main/release-notes/releases-index.json) |
| .NET SDK | 10.0.405 | MIT | [release index](https://github.com/dotnet/core/blob/main/release-notes/releases-index.json) |
| EF Core | 10.0.16 | MIT | [efcore](https://github.com/dotnet/efcore) |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 10.0.16 | MIT | [aspnetcore](https://github.com/dotnet/aspnetcore/blob/v10.0.16/LICENSE.txt) |
| Microsoft.EntityFrameworkCore.Design (build only) | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.Design/10.0.16) |
| dotnet-ef (local tool) | 10.0.16 | MIT | [NuGet](https://www.nuget.org/packages/dotnet-ef/10.0.16) |
| Npgsql EF Core provider | 10.0.4 | PostgreSQL License | [efcore.pg](https://github.com/npgsql/efcore.pg) |
| PostgreSQL image | `postgres:18.7` | PostgreSQL License | [image tags](https://github.com/docker-library/official-images/blob/master/library/postgres) |
| Angular core, localize / CLI, build | 22.3.4 / 22.3.2 | MIT | [npm](https://www.npmjs.com/package/@angular/core) |
| Angular Material and CDK | 22.3.6 | MIT | [npm](https://www.npmjs.com/package/@angular/material) |
| TypeScript | 6.0.3; Angular 22 requires `>=6.0 <6.1` | Apache-2.0 | [npm](https://www.npmjs.com/package/@angular/build) |
| Tailwind CSS | 4.3.5 | MIT | [npm](https://www.npmjs.com/package/tailwindcss) |
| @tailwindcss/postcss | 4.3.5 | MIT | [npm](https://www.npmjs.com/package/@tailwindcss/postcss) |
| RxJS | 7.8.0 | Apache-2.0 | [npm](https://www.npmjs.com/package/rxjs) |
| tslib | 2.3.0 | 0BSD | [npm](https://www.npmjs.com/package/tslib) |
| Transloco | 8.4.1 | MIT | [npm](https://www.npmjs.com/package/@jsverse/transloco) |
| Node.js (build only) | 24.24.0; Angular 22 accepts `^24.15.0` | MIT | [image tags](https://github.com/docker-library/official-images/blob/master/library/node) |
| xUnit | `xunit.v3` 4.0.4 | Apache-2.0 | [NuGet](https://www.nuget.org/packages/xunit.v3) |
| Microsoft.AspNetCore.Mvc.Testing (tests only) | 10.0.16 | MIT | [aspnetcore](https://github.com/dotnet/aspnetcore/blob/v10.0.16/LICENSE.txt) |
| Testcontainers.PostgreSql | 4.17.0 | MIT | [repository](https://github.com/testcontainers/testcontainers-dotnet) |
| Microsoft.Extensions.TimeProvider.Testing | 10.11.1 | MIT | [dotnet/extensions](https://github.com/dotnet/extensions) |
| Vitest | 5.1.2 | MIT | [npm](https://www.npmjs.com/package/vitest) |
| jsdom (tests only) | 31.0.0 | MIT | [npm](https://www.npmjs.com/package/jsdom) |
| Playwright Test | 1.66.1 | Apache-2.0 | [npm](https://www.npmjs.com/package/@playwright/test) |

Notes:

- All NuGet versions tried in T001 restored exactly. Npgsql 10.0.4 was built against EF Core 10.0.15.
- Prettier, which Angular CLI generates by default, is not used.
- PostgreSQL 19.0 exists but is a first release. Version 18 is enough for this spec.
- `Testcontainers.XunitV3` 4.17.0 is built against xUnit 3.2.2, so it is not used. A small assembly fixture replaces it.
- ECharts is not installed until spec 005. Serilog, System.CommandLine, MediatR and an architecture-test library are not needed.
- Versions are pinned with `global.json`, Central Package Management and `package-lock.json`.

## 3. Structure and allowed dependencies

```text
tunari-ledger/
├── compose.yaml
├── compose.dev.yaml            # publishes db on 127.0.0.1 for local development
├── Dockerfile
├── TunariLedger.slnx
├── global.json  Directory.Build.props  Directory.Packages.props
├── src/
│   ├── TunariLedger.Domain/          # empty until spec 001
│   ├── TunariLedger.Application/     # ICurrentUser
│   ├── TunariLedger.Infrastructure/  # EF Core, Identity, password policy, security events
│   └── TunariLedger.Api/             # endpoints, middleware, console command, composition root
├── web/
│   ├── public/i18n/en.json
│   └── src/app/
│       ├── core/        # auth state and guard, HTTP interceptors, i18n setup
│       ├── shell/       # toolbar and user menu
│       └── features/    # sign-in, home
├── tests/
│   ├── TunariLedger.UnitTests/         # password policy, argument parsing, architecture
│   ├── TunariLedger.IntegrationTests/  # API and command against PostgreSQL
│   ├── e2e/                            # Playwright against Docker Compose
│   └── compose/                        # slow-database override and terminal driver
├── tools/                              # password-list generator
├── docs/adr/
└── .github/workflows/ci.yml
```

| Project | May reference |
|---|---|
| Domain | Base class library only |
| Application | Domain |
| Infrastructure | Application, Domain, ASP.NET Core Identity, EF Core, Npgsql |
| Api | Application, Infrastructure; `Microsoft.EntityFrameworkCore.Design` at build time only, never published |
| `web/features` | `web/core`; never another feature |

- `ICurrentUser` exposes only `Guid OwnerId`. Its implementation reads the session in Api.
- Authentication has no Application handlers: it is infrastructure, not business logic. The in-house handler pattern starts in spec 001, when a use case needs it.
- Domain stays empty so the boundary test covers it from the first commit.

## 4. Data model and migrations

`AppDbContext` derives from `IdentityUserContext<AppUser, Guid>`, which omits roles. Identity schema version is set explicitly to `Version2`; version 3 adds the passkeys table, which is out of scope.

Identity reads the schema version from `IdentityOptions` and silently uses version 1 when that option is not registered. `AddInfrastructure` registers it, and `AppDbContext` throws if it receives any other version.

Every table, column, key and index in the `auth` schema uses `snake_case`, applied by a small helper in Infrastructure. `__EFMigrationsHistory` keeps EF Core's own name and stays in `public`.

| Table | Purpose | Key points |
|---|---|---|
| `auth.users` | `AppUser : IdentityUser<Guid>` | `Id` is a GUID v7 and is the `OwnerId`. `UserName` equals the email. Unique indexes on normalized user name and email. User name, email and their normalized forms are required |
| `auth.user_claims`, `auth.user_logins`, `auth.user_tokens` | Required by Identity's user context | Empty in this spec |
| `auth.security_events` | Security log (R18) | `id` uuid v7, `occurred_at` timestamptz (indexed), `event_type` varchar(64), `reason` varchar(64) null, `ip` inet null, `user_id` uuid null |

- `security_events.user_id` has no foreign key: history must not depend on the user row.
- One initial EF Core migration creates everything. There is no seed data and no default user.
- The connection string is read from `ConnectionStrings__Default`.
- `migrate` exits with 0 when the database is up to date, 1 when it fails and 2 when it receives arguments.

**How the database becomes ready**

1. `db` starts. Its health check uses TCP: `pg_isready -h 127.0.0.1`. On first start the official image runs a temporary server that [does not listen on TCP](https://github.com/docker-library/postgres/blob/master/docker-entrypoint.sh), so a socket check could report ready too early.
2. `migrate` waits for `service_healthy`, runs `MigrateAsync()` and exits with 0. EF Core 9 and later [lock the database while migrating](https://github.com/dotnet/EntityFramework.Docs/blob/main/entity-framework/core/managing-schemas/migrations/applying.md).
3. `app` waits for `service_completed_successfully`. If a migration fails, `app` does not start and `docker compose logs migrate` shows why.

The app never migrates on its own. Once real data exists, a backup can be taken between steps.

## 5. API contracts

All bodies are JSON. Errors use `application/problem+json` with `type`, `status`, `title` and `code`. The UI translates `code` and never displays `title`. The default `traceId` extension is removed because it would make the three failures in R9 differ; it stays in server logs.

| Endpoint | Session | Anti-forgery | Success | Errors |
|---|---|---|---|---|
| `GET /api/auth/me` | Optional | No | 200 `{ "email" }` | 401 `auth.session_required` |
| `POST /api/auth/login` `{ "email", "password" }` | No | Yes | 200 `{ "email" }` and session cookie | 400, 401 `auth.invalid_credentials`, 429 |
| `POST /api/auth/logout` | Yes | Yes | 204, session cookie deleted | 400, 401 |
| `POST /api/auth/logout-all` | Yes | Yes | 204, cookie deleted and security stamp renewed | 400, 401 |

| Status | Code | When |
|---|---|---|
| 400 | `request.invalid` | Malformed body or missing field |
| 400 | `request.https_required` | Plain HTTP on a host other than localhost |
| 400 | `auth.antiforgery_invalid` | Missing or invalid anti-forgery token |
| 401 | `auth.invalid_credentials` | Unknown email, wrong password or locked account |
| 401 | `auth.session_required` | No valid session |
| 404 | `request.not_found` | Unknown `/api` route; it never falls back to the SPA |
| 429 | `auth.too_many_attempts` | Rate limit; includes `Retry-After` when available |
| 500 | `server.unexpected` | Unhandled error, without details |

- `me` always issues a fresh anti-forgery token, also with a 401. That is how the SPA obtains its first token without a fifth endpoint.
- `login`, `logout` and `logout-all` also issue a new token, because tokens are tied to the current user.
- `me` returns no `OwnerId`: the UI does not need it.
- Validation errors name the field, never its value.
- Any other client error, such as 405, 413 or 415, keeps its status and uses `request.invalid`.

**SPA behavior**

- `index.html` answers every `GET` or `HEAD` outside `/api` whose path has no file extension. A missing file returns 404, so the last segment of a page address must not contain a dot.
- The API serves `wwwroot`. Without `index.html`, pages return 404 and the API still works.
- A route guard calls `me`. Without a session it navigates to `/sign-in?returnUrl=...`.
- `returnUrl` is accepted only if it starts with a single `/`, contains no backslash, resolves to the same origin and is not under `/api`. Otherwise the user goes home.
- On `auth.antiforgery_invalid`, the client calls `me` once and retries the request once.
- On a 401 from any call except `login` and `me`, it goes to sign-in.

## 6. Security configuration

**Middleware order**: forwarded headers → single IP form → exception handling → HTTPS guard → cookie policy → SPA fallback and static files → routing → rate limiter → authentication → authorization → anti-forgery → endpoints.

### Cookies on `http://localhost`

| Cookie | `HttpOnly` | `Secure` | `SameSite` | Lifetime |
|---|---|---|---|---|
| `tunari-ledger.session` | Yes | Yes | Strict | 14 days, sliding, persistent |
| `tunari-ledger.antiforgery` | Yes | Yes | Strict | Browser session |
| `tunari-ledger.xsrf` | No: Angular must read it | Yes | Strict | Browser session |

- **Problem**: the anti-forgery service [throws on plain HTTP](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Antiforgery/src/Internal/DefaultAntiforgery.cs#L256-L264) when its own cookie uses `SecurePolicy.Always`.
- **Solution**: that option stays at `SameAsRequest`, and `UseCookiePolicy` with `Secure = Always` [adds `Secure` to every cookie](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Security/CookiePolicy/src/ResponseCookiesWrapper.cs#L227-L250) as it is written. No environment-specific branch is needed.
- Browsers [ignore the HTTPS requirement of `Secure` on localhost](https://github.com/mdn/content/blob/main/files/en-us/web/http/reference/headers/set-cookie/index.md). CI checks Chromium and Firefox; criterion 17 covers Chrome, Edge and Firefox by hand. Safari is not covered.
- The `__Host-` prefix requires a secure page, so it is left for the deployment spec.
- Cookies on localhost are shared across ports, hence the full product name in each cookie.

### HTTPS beyond localhost (R2)

A small middleware rejects plain HTTP unless the host is `localhost`, `127.0.0.1` or `[::1]`. It runs after forwarded headers, so HTTPS ended at a trusted proxy counts. `AllowedHosts` defaults to those three and is configurable. The framework filters hosts before the app's own middleware, so a host outside that list gets the framework's 400, without an error code.

### Anti-forgery (R14)

- The built-in middleware [records the result without rejecting, and skips `DELETE`](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Antiforgery/src/AntiforgeryMiddleware.cs). A small custom middleware calls `IAntiforgery.ValidateRequestAsync` for every `/api` request except `GET`, `HEAD`, `OPTIONS` and `TRACE`. New endpoints are protected without opting in.
- It runs after authorization, so an expired session returns 401 instead of a misleading 400.
- Angular's `withXsrfConfiguration` reads `tunari-ledger.xsrf` and sends `X-XSRF-TOKEN`. This cookie is not a credential: it is useless without the `HttpOnly` anti-forgery cookie.

### Session, security stamp and sign-out (R8, R12, R13)

- `ExpireTimeSpan` is 14 days with `SlidingExpiration`; `isPersistent` is always true.
- `SecurityStampValidatorOptions.ValidationInterval` is 5 minutes. A successful validation [also renews the cookie](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Identity/Core/src/SecurityStampValidator.cs). A session can therefore expire up to 5 minutes early, never late. This matches the tolerance in R12.
- `logout` deletes the cookie. `logout-all` renews the stamp first and then deletes it. A copy of the current cookie stops working within 5 minutes, like any other session.
- Use `AddIdentityCookies()`, not only the application cookie: when validation fails, the validator signs out the two-factor remember-me scheme without checking that it exists.
- Cookie redirects are replaced by 401 and 403 responses.

### Passwords and lockout (R6, R7, R9, R10)

- One custom validator replaces Identity's. It counts Unicode code points and applies length, email, app name and list checks. The app-name check ignores case, spaces and hyphens.
- Passwords are normalized to NFC before hashing and verifying, as [NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b.html) recommends. Otherwise "ñ" typed on two systems could produce different hashes.
- Hashing stays PBKDF2-HMAC-SHA512, raised from Identity's default 100,000 to 220,000 iterations, the [OWASP value](https://github.com/OWASP/CheatSheetSeries/blob/master/cheatsheets/Password_Storage_Cheat_Sheet.md).
- Lockout is 5 failures and 15 minutes. Identity checks the lockout before the password, so attempts during it are not counted.
- Unknown emails and locked accounts also run one hash verification, to reduce the timing difference. Equal timing is not guaranteed.

### Rate limiting and client IP (R11)

- The built-in `SlidingWindowRateLimiter` applies to `login` only: 10 permits per minute, 60 segments, no queue, partitioned by IP. A fixed window would allow 20 attempts around a window boundary.
- It runs before anti-forgery and counts every attempt, valid or not. Counters live in memory and reset on restart.
- **Inside Docker on localhost**, the app usually sees the bridge gateway address instead of the browser's. All local browsers then share one limit and one logged IP. This is acceptable for local use and the README says so.
- IPv4-mapped IPv6 addresses are converted to IPv4 once, before rate limiting and logging, so each client has a single form.
- **Behind a proxy**, only `X-Forwarded-For` and `X-Forwarded-Proto` are read, and only from addresses configured by environment variable (`Proxy__TrustedAddresses`, `Proxy__TrustedNetworks`). `Proxy__ForwardLimit` is 1 by default and configurable for chained proxies. Lists are separated by semicolons, and networks use CIDR notation. An invalid value stops the web server, but not `migrate`.
- The framework's default trusted entries are cleared. With nothing configured, the forwarded-headers middleware is not added, so a client cannot forge its IP. Clearing the lists is not enough: when both are empty, the framework trusts every address. `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is not used, because it [does not restrict which proxies are trusted](https://github.com/dotnet/AspNetCore.Docs/blob/main/aspnetcore/host-and-deploy/proxy-load-balancer.md).
- A forgotten proxy setting fails safe: requests share the proxy's limit and plain HTTP is rejected.

### Data Protection (R3)

- Keys are stored in their own volume, separate from the database, with a fixed application name. A leaked database backup then cannot be used to forge sessions.
- Keys are not encrypted at rest. This is accepted for local use and must be reviewed in the deployment decision.
- Losing this volume ends all sessions but loses no data.

## 7. Console command, password list and security log

### Command (R4, R5)

```text
docker compose exec app tunari-ledger users create --email ana@example.com
docker compose exec app tunari-ledger users reset-password --email ana@example.com
```

- `tunari-ledger` is a small wrapper that runs the Api assembly with arguments. It reuses the same configuration and services without starting the web server. `migrate` is another verb of the same assembly.
- The password is asked twice and never echoed. Compose [allocates a terminal by default](https://github.com/docker/compose/blob/main/docs/reference/compose_exec.md). Without a terminal the command fails with an explanation; it does not read passwords from a pipe.
- Unknown arguments, including `--password`, are rejected without repeating their value.
- Exit codes: 0 done, 1 rejected or failed, 2 wrong usage.
- A reset replaces the password, clears the lockout and writes its event in one transaction. Replacing the password renews the security stamp.

### Local password list (R6)

- **Source**: three [SecLists](https://github.com/danielmiessler/SecLists) files (MIT), at a pinned commit: `Pwdb_top-1000000`, `xato-net-10-million-passwords-1000000` and `100k-most-used-passwords-NCSC`.
- **Filter**: only entries of 15 characters or more matter, since shorter passwords already fail. Entries containing `@` are dropped because they may be email addresses. About 16,000 remain after lowercasing and removing duplicates.
- **Format**: an embedded resource with the first 16 hexadecimal characters of each SHA-256, sorted; about 270 KB. Accidental matches are negligible at this size.
- **Lookup**: the candidate is normalized and lowercased, then compared as a whole.
- A script in `tools/` rebuilds the file. The SecLists notice goes in `THIRD-PARTY-NOTICES.md`.
- Hashing keeps readable leaked credentials out of the repository (principle III). It does not make the list secret.

### Security log (R18, R19)

| Event | User ID | Reason |
|---|---|---|
| `sign_in_succeeded` | Yes | |
| `sign_in_failed` | If known | `unknown_user`, `wrong_password` or `locked_out` |
| `lockout_started` | Yes | |
| `sign_in_rate_limited` | No | |
| `signed_out_everywhere` | Yes | |
| `user_created`, `password_reset` | Yes; no IP address | |

- One writer sends each event to `ILogger` (JSON on stdout) and to `auth.security_events`. The table keeps events from the console command, which never reach the container log, and survives recreating containers.
- The email that was typed is never logged. HTTP body logging and EF Core sensitive-data logging stay off.
- Every 429 goes to stdout. The table keeps at most about one per IP per minute, so an attack cannot fill it quickly.
- The caller chooses the method. `TryWriteAsync`, for web requests, uses its own connection, logs a failure and never throws. `WriteAsync`, for the console command, needs an open transaction, joins it, and a failure cancels the operation.
- Web events go to stdout before the table, so they survive a failed insert. Console events go to stdout after the insert and just before the commit.
- The factories of `SecurityEvent` are the only way to create an event, so a combination outside this table does not compile. The caller passes the IP address and the user ID.
- The event ID is a GUID v7 made from the event's own time, and it appears in both destinations.
- JSON logging applies to the whole process, including `migrate`. Scopes are included, so each line of a request carries its trace ID.

**Retention: 180 days.** Sessions have no maximum lifetime, so the sign-in behind a stolen session can be months old. Half a year leaves room to investigate without keeping IP addresses indefinitely.

**Deletion**: the writer deletes events older than 180 days each time it inserts one, using the `occurred_at` index. The table only grows on insert, so trimming there needs no scheduler, extra container or setting. The trade-off is that if nothing is logged for a while, old rows stay until the next event. An event of exactly 180 days is kept. Both steps are one SQL statement, so if the deletion fails, the event is not stored in the table either.

Container logs are limited separately in Compose: 3 files of 10 MB per service.

## 8. Globalization in Angular

| Criterion | `@angular/localize` 22.3.4 | Transloco 8.4.1 | ngx-translate 18.2.0 |
|---|---|---|---|
| Model | Text in templates, translated at build | Keys in JSON, translated at run time | Keys in JSON, translated at run time |
| Builds | [One copy per locale](https://github.com/angular/angular/blob/main/adev/src/content/guide/i18n/merge.md) | One | One |
| Change language | Load another build; runtime loading [needs a refresh](https://github.com/angular/angular/blob/main/packages/localize/src/translate.ts) | Without a reload | Without a reload |
| API error codes | Needs a hand-written map | Direct key: `errors.{code}` | Direct key |
| Development server | One locale at a time | All | All |
| Missing text | Can fail the build | Needs a test | Needs a test |
| License | MIT, by the Angular team | MIT, third party | MIT, third party |

**Recommendation: Transloco.**

- It fits R17 directly: no visible text in templates, and error codes map to keys.
- It keeps one build and one deployment, and leaves amount and date formats independent of language, as spec 001 requires.
- ngx-translate would also work. Transloco is preferred for its scopes, which load translations per feature when the app grows.
- The cost is a third-party dependency and no compile-time check. Tests cover the second point.

Implementation rules:

- Only `en.json` ships. It includes page titles, accessible labels and Angular Material's own texts. The product name is always "Tunari Ledger".
- A test checks that every API error code has a key in `en.json`.
- The pseudo-language exists only in Playwright: it intercepts `en.json` and wraps every value in markers. Nothing test-only ships.
- Only `.js` and `.css` files with a content hash in their name are cached, for one year. Everything else, including `index.html` and `en.json`, is served with `no-cache`.
- Fonts are system fonts and icons are local SVG files, so no page calls a third party.

## 9. Docker Compose

| Service | Image | Waits for | Published port | Volume |
|---|---|---|---|---|
| `db` | `postgres:18.7` | | None | `db-data` at `/var/lib/postgresql` |
| `migrate` | App image | `db` healthy | None | |
| `app` | App image | `migrate` completed | `127.0.0.1:8080` | `app-keys` at `/var/lib/tunari-ledger/keys` |

- PostgreSQL 18 [changed the volume path](https://github.com/docker-library/docs/blob/master/postgres/content.md#pgdata). The older `/var/lib/postgresql/data` must not be used.
- The multi-stage `Dockerfile` builds Angular with Node, publishes .NET with the SDK, and copies both into `mcr.microsoft.com/dotnet/aspnet:10.0.16`. It runs as the image's non-root `app` user. The keys directory is created with that owner, and a new named volume [copies its content](https://github.com/docker/docs/blob/main/content/manuals/engine/storage/volumes.md) from the image.
- Fictional defaults are written as `${VARIABLE:-value}`, so no `.env` file is needed. The host port is `TUNARI_LEDGER_PORT`.
- `POSTGRES_PASSWORD` only applies when the volume is first created. The README explains this.
- After pulling changes, use `docker compose up --build`; plain `up` reuses the existing image.
- `docker compose down` keeps the data. `docker compose down -v` deletes it.
- For development, `compose.dev.yaml` publishes `db` on localhost while the API runs from the IDE and Angular from `ng serve` with its proxy.
- There is no restart policy or app health check. Both belong to the deployment decision.

## 10. Tests and CI

### Test levels

| Level | Tool | Covers |
|---|---|---|
| Unit | xUnit | Password policy, argument parsing, project boundaries, error codes. References Api |
| Integration | xUnit, `WebApplicationFactory`, Testcontainers | API, command, cookies, clock, security log |
| Frontend unit | Vitest | `returnUrl` validation, interceptors, guard |
| End to end | Playwright against Compose | Clean start, persistence, navigation, pseudo-language |

- One PostgreSQL container starts per test run, using the same image version as Compose. Each test class gets its own database, copied from a migrated template, so tests do not depend on order.
- The test client uses `https://localhost`, because .NET's `CookieContainer` does not send `Secure` cookies over HTTP. One extra test uses `http://localhost` with a manual cookie header, to prove section 6.
- Each test sets its own client IP through test-only middleware, so rate limits do not interfere. Without a client IP, the framework trusts forwarded headers and those tests would prove nothing.
- `global.json` sets `"test": { "runner": "Microsoft.Testing.Platform" }`. Without it, `dotnet test` fails with this stack.

### Controlled clock

| Component | Clock | Test approach |
|---|---|---|
| Session cookie and security stamp | `TimeProvider` | `FakeTimeProvider`, moved forward |
| Security events and retention | `TimeProvider` | `FakeTimeProvider` |
| Identity lockout | [`DateTimeOffset.UtcNow`](https://github.com/dotnet/aspnetcore/blob/v10.0.16/src/Identity/Extensions.Core/src/UserManager.cs#L2103) | Check that `LockoutEnd` is 15 minutes ahead, then move it to the past in the database |
| Rate limiter | [`Stopwatch`](https://github.com/dotnet/runtime/blob/v10.0.16/src/libraries/System.Threading.RateLimiting/src/System/Threading/RateLimiting/SlidingWindowRateLimiter.cs#L278) | Send 11 requests immediately; the window's end is not tested |

The fake clock starts at the real current time and only moves forward, because lockout and Data Protection keep using the real clock.

### GitHub Actions

Runs on every pull request and on pushes to `main`, with read-only permissions and actions pinned by commit SHA.

| Job | Steps |
|---|---|
| `backend` | Restore, build with warnings as errors, unit and integration tests |
| `frontend` | `npm ci`, production build, Vitest |
| `e2e` | Clean checkout, `docker compose up` with a delayed database, create a user, Playwright on Chromium and Firefox |

- All three are required checks on `main`.
- The `e2e` job drives the hidden prompt through a pseudo-terminal (Python's `pty`), so the command needs no test-only input path.
- Playwright traces may contain session cookies. They are uploaded only on failure, contain fictional users, and are kept for 7 days.

### Acceptance criteria

| # | Proof | Where |
|---|---|---|
| 1 | Delay the database 20 seconds; check that every published port binds to 127.0.0.1; create a user through the terminal; sign in | `e2e` |
| 2 | Save the browser session, run `down` and `up` without `-v`, and open home without signing in | `e2e` |
| 3 | Create a second user; duplicate email with different case, unknown user and `--password` fail and change nothing | Integration |
| 4 | Boundary table: 14, 15, 128 and 129 characters, listed value, email, app name variants, lowercase phrase | Unit |
| 5 | Two users with one password: stored values differ and neither contains it | Integration |
| 6 | Lock, reset, sign in with the new password; the old one fails; the earlier session fails just after 5 minutes | Integration, fake clock |
| 7 | Compare status, content type and body bytes of the three failures | Integration |
| 8 | Fifth failure locks; the correct password fails; `LockoutEnd` does not move; it works after moving `LockoutEnd` to the past | Integration |
| 9 | Eleven immediate attempts from one IP: the last returns 429; another IP is not limited; a forged `X-Forwarded-For` does not help | Integration |
| 10 | Use on day 13, valid on day 26; a second session unused for 14 days and 5 minutes returns 401 | Integration, fake clock |
| 11 | Two users with two sessions each; both sign-out options; check `me` for all four before and after 5 minutes | Integration, fake clock |
| 12 | Every state-changing `/api` endpoint, found from the route table, fails without a token; check cookie attributes | Integration |
| 13 | Open a protected page, sign in and return; external, `//host` and backslash targets go home | `e2e` and Vitest |
| 14 | Intercept `en.json` with markers; all visible text, titles and labels carry them, except the user's email | `e2e` |
| 15 | Trigger every event; check table and stdout; search all captured logs and error bodies for the test passwords, tokens and cookies | Integration |
| 16 | Domain and Application reference only allowed assemblies and packages; the same check must fail against Infrastructure | Unit |
| 17 | Manual: Chrome, Edge and Firefox on localhost; sign in, both sign-out options, 360 px width | Pull request checklist |
| 18 | Manual: try to merge with a failing check and to push to `main`; attach both results | Pull request checklist |
| 19 | Manual: check that the public repository has README, `CONTRIBUTING.md`, MIT license and ADR 0001. The name check is already done | Pull request checklist |

Additional tests: plain HTTP on a non-localhost host is rejected (R2); forwarded headers work from a trusted proxy; events older than 180 days are deleted by the next insert; every error code has a translation.

## 11. Constitution check

| Principle | Result | Notes |
|---|---|---|
| I. Exact money | Not applicable | No amounts in this spec |
| II. Optional AI | Not applicable | No AI |
| III. No real data | Pass | Fictional defaults; leaked passwords only as hashes; no secrets in logs |
| IV. Isolation per user | Pass | No user-owned business data yet. `me` is tested with two users |
| V. Replaceable authentication | Pass, wording to clarify | "Tokens MUST NOT be exposed to browser code" can be read as covering the anti-forgery token, which Angular must read |
| VI. Simplicity | Pass | No speculative abstraction; one new runtime dependency outside the approved stack (Transloco) |
| VII. Proven criteria | Pass | All 19 criteria are mapped; integration tests use PostgreSQL |
| Technical constraints | Amendment needed | Playwright and Vitest are not listed |

**Amendment 1.1.0**, approved with this plan and applied in the pull request:

1. Tests: "xUnit, Testcontainers, Vitest and Playwright".
2. Principle V: "Authentication tokens MUST NOT be exposed to browser code. The anti-forgery token is not an authentication token."

No existing spec changes because of it.

## 12. Risks

| Risk | Response |
|---|---|
| A parallel request can renew the cookie just as "Sign out" deletes it | Low probability: renewal happens at most every 5 minutes. The SPA stops sending requests while signing out |
| Simultaneous wrong passwords may count as one failure, because Identity uses optimistic concurrency | The limit of 10 attempts per minute per IP bounds it |
| Anyone who knows the email can keep the account locked | Accepted in R10. Review before public deployment |
| An IPv6 client can change address to avoid the rate limit | Local use only for now. Consider limiting by /64 network at deployment |
| Data Protection keys are not encrypted at rest | Separate volume; review at deployment |
| `migrate` could break the app if it fails halfway | The app does not start; restore a backup once real data exists |
| No Content Security Policy yet | Add to the deployment decision, before use beyond localhost |

## 13. To prove first during implementation

All seven checks ran on 2027-01-01 in a throwaway prototype outside the repository. None failed.

| # | Check | Task | Result | Evidence |
|---|---|---|---|---|
| 1 | Cookies on `http://localhost` | T002 | Passed | Playwright 1.66.1, 14 of 14, run twice on headless Chromium 161.0.8219.4 and Firefox 162.0.1. No anti-forgery exception over HTTP. All 8 `Set-Cookie` headers carry `Secure`, and both browsers send the cookies back. Controls: `SecurePolicy.Always` on the anti-forgery cookie throws; without the cookie policy no cookie carries `Secure` |
| 2 | `FakeTimeProvider` controls expiry and stamp validation | T001 | Passed | Used on day 13, valid on day 26. Unused for 14 days and 5 minutes: 401. After a stamp change: 200 at 4:59 and 401 at 5:01. Without a stamp change: 200 at 5:01 |
| 3 | The three 401 responses are identical | T001 | Passed | Same status, content type and 131 body bytes. With `traceId` the bodies differ |
| 4 | Keys volume with the non-root user | T003 | Passed | Docker Desktop 4.103.0 on WSL 2, engine 29.10.2, Compose 5.8.1, run twice. UID 1654 writes its key on first start; the key survives `down` and `up`. Controls: without the owned directory in the image, writing fails; without a volume, the key is lost |
| 5 | xUnit 4.0.4, Testcontainers 4.17.0 and .NET 10 | T001 | Passed | `dotnet test`, 6 of 6, run twice. SDK 10.0.405, runtime 10.0.16, `postgres:18.7` |
| 6 | Transloco 8.4.1 with Angular 22 | T004 | Passed | `node:24.24.0`, npm 11.21.3. No peer conflict. Production build and one Vitest 5.1.2 test pass, run twice. Chromium shows the texts from `en.json`. Control: a missing translation fails the test |
| 7 | Client IP inside Docker Desktop | T003 | Passed | The app sees the network gateway as `::ffff:172.19.0.1` for every client on Windows. A forged `X-Forwarded-For` changes nothing |

Not covered by these checks: Identity's own cookie setup over HTTP, Angular's `withXsrfConfiguration`, installed Chrome, Edge and Firefox, Docker Engine on Linux, forwarded-header configuration, and changing language.

Findings for implementation:

- T007: pin the SDK in `global.json`. CI and the Docker build must use a compatible SDK.
- T008: CI and the Docker build use Node 24.24.0. Pin exact versions instead of the ranges generated by Angular CLI. A misspelled translation key does not fail the build; the page shows the key.
- T013: the base image does not activate its `app` user. The `Dockerfile` creates the keys directory with that owner and ends with `USER $APP_UID`. Without write access to the keys, the app still starts and fails only when something uses them.
- T017: set `HttpContext.User` after sign-in and before issuing the anti-forgery token. Set the redirect handlers on the existing cookie events; replacing the whole `Events` object may drop the stamp validator (not tested).

## 14. ADRs

| ADR | Decision |
|---|---|
| 0001 | Session cookie with ASP.NET Core Identity: same origin, no JWT, anti-forgery, keys in their own volume |
| 0002 | Migrations in a one-shot service |
| 0003 | Security events in PostgreSQL and stdout, with 180-day retention |
| 0004 | Transloco for globalization |
| 0005 | Playwright and Vitest, with the constitution amendment |

## 15. Next step

Copy this file to `specs/000-foundations/plan.md`, the location used by [Spec Kit 1.5.1](https://github.com/github/spec-kit/blob/v1.5.1/templates/plan-template.md). Then generate `tasks.md` for review. Research, data model and contracts are included here instead of in separate files.


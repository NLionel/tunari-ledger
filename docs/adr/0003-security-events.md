# ADR 0003: Security events in PostgreSQL and stdout

**Status**: Accepted | **Date**: 2027-01-02 | **Spec**: 000 Foundations

## Context

Spec 000 requires a log of sign-ins, lockouts, rate-limited attempts, global sign-outs, user creation
and password resets. It must help to investigate a stolen session, never contain a credential, and
never stop a user from signing in because the log itself failed.

Container logs alone are not enough: they are lost when the container is recreated, and events from
the console command never reach them.

## Decision

`SecurityEventWriter` sends each event to stdout, as JSON, and to the table `auth.security_events`.

- **Two methods, chosen by the caller.** `TryWriteAsync` is for web requests: it logs a failure and
  never throws. `WriteAsync` is for console commands: it joins their transaction, and a failure
  cancels the operation.
- **Separate connection for web events.** A failed insert cannot break the transaction of the request.
- **Order.** Web events go to stdout first, so they survive a database failure. Console events go to
  stdout only after the insert, so a rejected operation does not look completed.
- **Closed list.** The factories of `SecurityEvent` are the only way to create one. The caller passes
  the IP address and the user ID; Infrastructure does not know the HTTP request.
- **Retention of 180 days.** Sessions have no maximum lifetime, so the sign-in behind a stolen session
  can be months old. Each insert deletes older events in the same SQL statement. An event of exactly
  180 days is kept.

## Alternatives considered

- **Only stdout**: loses history when the container is recreated, and misses console events.
- **Only the table**: loses events exactly when the database fails.
- **`SaveChanges`**: would also save unrelated pending changes, and a failure would leave the event in
  the context.
- **Scheduled deletion**: needs a scheduler or another container. The table only grows on insert.

## Consequences

- If nothing is logged for a while, old events stay until the next insert.
- If the deletion fails, the new event is not stored in the table either. Its line in stdout remains.
- If the commit of a console command fails after the insert, stdout shows an event that did not
  happen. `WriteAsync` must be the last step before the commit.
- A web event uses a second connection for a moment. If the database does not answer, the request waits
  for the connection or command timeout.
- All logs of the process are JSON, including those of `migrate`.
- `Include Error Detail` must stay off in the connection string: it would write row values to the log.

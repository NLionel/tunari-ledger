## What and why

<!-- What changes, and the reason. Link the spec or issue. -->

## How it was verified

<!-- Tests, commands and manual steps, with their results. Say what was not verified. -->

## Constitution compliance

Checked against `.specify/memory/constitution.md`. Write "n/a" next to a line that does not apply.

- [ ] I. Amounts use `decimal` plus a currency code, and calculations are tested
- [ ] II. The change works with AI disabled, and nothing suggested by AI is saved without approval
- [ ] III. No real data, credentials or keys in code, tests, logs, screenshots or this pull request
- [ ] IV. User-owned data is filtered by `OwnerId`, with a two-user test for each endpoint
- [ ] V. Business code depends only on `ICurrentUser`, and no authentication token reaches browser code
- [ ] VI. No abstraction without a current need, and every new dependency has its license checked
- [ ] VII. Every acceptance criterion has an automated test or a written manual step

Exceptions to V, VI or VII, with their justification: none

## Before merging

- [ ] The spec and the README describe what was actually built
- [ ] Architecture decisions have an ADR in `docs/adr/`
- [ ] If the constitution changes: reason, effect on existing specs, and owner approval are stated above

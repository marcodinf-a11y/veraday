# Domain Docs

This repository has multiple domain contexts.

## Before exploring

- Read `CONTEXT-MAP.md` at the repository root.
- Follow it to each `CONTEXT.md` relevant to the topic. Personal Productivity currently lives in the root `CONTEXT.md`; Calendar lives in `calendar/CONTEXT.md`.
- Read system-wide decisions under `docs/adr/` that touch the area being explored.
- If context-scoped ADR directories are added later, read the applicable ones as well.

If a referenced file does not exist, proceed silently. Domain documentation is created lazily as terms and decisions resolve.

## Use canonical language

Use terms exactly as defined in the relevant context glossary in issue titles, proposals, hypotheses, tests, and implementation. Do not drift to synonyms listed under `_Avoid_`.

If a needed concept is absent, reconsider whether it belongs or note the gap for `domain-modeling`.

## Flag ADR conflicts

Surface any contradiction with an existing ADR explicitly rather than silently overriding it.

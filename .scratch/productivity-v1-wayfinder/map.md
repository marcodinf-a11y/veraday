# Find the way to an implementation-ready Productivity v1

Label: `wayfinder:map`

## Destination

An implementation-ready version-one product and architecture specification for the local-first Personal Productivity app, including its optional Time Block Calendar and a passed-or-failed Avalonia feasibility gate, with enough resolved detail to generate tracer-bullet implementation tickets without further product decisions.

## Notes

- This map plans decisions and bounded feasibility prototypes; it does not implement the destination.
- Every session reads `CONTEXT-MAP.md`, the relevant context glossaries, and applicable ADRs before working.
- Use `grill-with-docs` for product decisions, `domain-modeling` for vocabulary, `codebase-design` for seams and deep modules, `research` for primary-source investigations, and `prototype` for disposable evidence.
- Standing constraints include all-C#, local-first offline operation, end-to-end encryption, a deterministic local planner, optional Calendar Sources, and the performance budgets in ADR 0006.
- The future shared Calendar must remain isolated from private Personal Productivity data.

## Decisions so far

<!-- Closed ticket decisions are indexed here. Existing pre-map decisions live in CONTEXT files and ADRs. -->

- [Define the v1 vertical slice and acceptance journeys](issues/01-define-the-v1-vertical-slice.md) — v1 is one offline-capable capture-to-review loop with explicit Owner control, optional private Time Blocks, managed multi-method authentication kept separate from decryption, and cross-device trust journeys.
- [Establish the adherence-focused visual language](issues/02-establish-the-visual-language.md) — v1 uses a calm, mode-responsive editorial neo-brutalist system with a continuity-line motif, semantic color, explicit Owner agency, quiet completion feedback, and accessibility-first responsive rules.
- [Prove the Avalonia browser and PWA feasibility gate](issues/03-prove-avalonia-browser-feasibility.md) — Avalonia Browser failed the v1 PWA gate after Android safe update lost local data, laptop cold launch missed its budget, and closed-app offline reminders proved unavailable; retain the C# core and use Blazor WebAssembly per ADR 0002.
- [Prototype the deterministic planner contract](issues/04-prototype-the-planner-contract.md) — v1 uses three pure advisory planner queries over normalized immutable snapshots, with explicit constraint ordering, structured explanations and conflicts, stable tie-breaking, and Owner-confirmed replanning.
- [Investigate the operation-log synchronization protocol](issues/05-investigate-the-sync-protocol.md) — v1 uses a per-Owner encrypted relay log with contiguous replica identities, distinct published/received/applied milestones, causal conflict sets, acknowledgement-gated checkpoints, and SignalR only as a transport adapter and wake hint.
- [Investigate the end-to-end encryption and key lifecycle](issues/06-investigate-the-encryption-model.md) — v1 separates managed authentication from signed device authorization and uses random content epochs, versioned AEAD envelopes, HPKE device/Recovery grants, explicit forward-only retirement, encrypted attachments/backups, and a narrow Web Crypto port.

## Not yet specified

- Select the local persistence technology and final module architecture after the browser cryptography and synchronization failure prototypes resolve.
- Produce an integrated high-fidelity interaction prototype after v1 journeys, visual language, planner behavior, and Time Block Calendar behavior resolve; use continuous journeys to make the Owner's remaining nonspecific unease with the visual language concrete and revisit only what the evidence exposes.
- Define the end-to-end verification strategy after interfaces, performance risks, and platform choices stabilize.
- Synthesize the resolved map into the implementation-ready specification, then slice it into tracer-bullet implementation tickets.

## Out of scope

- A full Google Calendar replacement, shared calendars, and invitations beyond preserving the required Calendar context seam.
- Collaboration, permissions, or teams inside Personal Productivity.
- Goals, recursive Projects, a general knowledge-management system, or AI-dependent planning.
- Native Linux and Android delivery; v1 proves the shared Avalonia direction through the browser/PWA gate.
- Production implementation beyond disposable prototypes needed to resolve a decision.

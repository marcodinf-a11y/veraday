# Define the v1 vertical slice and acceptance journeys

Type: `grilling`
Status: `resolved`
Blocked by:

## Question

What exact owner journeys, behaviors, and explicit non-goals constitute the smallest coherent v1 that proves capture, processing, planning, execution, adaptation, and review with the optional Time Block Calendar?

## Answer

V1 is accepted through one integrated “messy day” journey from enrollment through Daily Review, a Weekly Review continuation, an optional Time Block Calendar variant, and cross-cutting security, synchronization, resilience, form-factor, and accessibility journeys. These are product outcomes; downstream tickets still decide the visual system, planner algorithm, calendar details, synchronization protocol, cryptographic mechanics, identity provider, and Avalonia feasibility.

### 1. Enroll and configure

- First-device enrollment requires a one-time online account and encryption setup. Account authentication is delegated to a managed identity provider and is separate from authorization to decrypt owner content.
- V1 authentication methods are email one-time code, Google, Apple, Microsoft, and optional passkeys. Multiple passkeys and multiple linked methods are allowed; matching email addresses never silently merge accounts.
- From an authorized device, the Owner can view, link, test, and revoke authentication methods after fresh authentication. At least one usable method must remain. Revoking an authentication method does not itself revoke an authorized device’s encryption access.
- SSH certificates are not an Owner sign-in method. They remain available only for possible future operational or self-hosting use.
- Enrollment generates and verifies retention of a human-storable Recovery Key. Authentication alone never releases the content-decryption key to a new device: that still requires approval from an authorized device or the Recovery Key. Losing every authorized device and the Recovery Key leaves encrypted content unrecoverable even if account authentication succeeds.
- Initial planning setup asks only for the Planning Time Zone, weekly Availability Pattern, and Capacity Buffer. A device time-zone change asks whether to retain or change the Planning Time Zone; it never silently reinterprets local-date intentions.
- After authorization, every core workflow remains fully functional offline indefinitely, whether synchronization is disabled or temporarily unavailable.

### 2. Capture and process without friction

- A global in-app quick capture is available at phone and desktop sizes. It saves plain text and optional file or photo attachments immediately as an Inbox Entry while offline, without requiring classification or metadata.
- The acceptance fixture clears Inbox Entries into each essential outcome: a standalone Action, an Active Project with an explicit Next Action, a Reference, and Trash.
- An Action may exist with only a concrete description, but it becomes a Plannable Action only after receiving an Estimated Duration. Acceptance shows an underspecified Action excluded from a Plan Proposal with an explanation, then becoming eligible after duration is added.
- Importance inherits from a Project or defaults to medium for a standalone Action; Energy Demand defaults to medium. Deadlines, Available From, Preferred Day, Execution Contexts, and Area are optional.
- A Reference has a title, text body, and optional attachments, is locally searchable, and may be linked from a Project or Action.

### 3. Organize Commitments without building a general hierarchy

- Projects are flat: there are no subprojects or Goals. They may have multiple Actions, explicit prerequisites, and one or more selected Next Actions.
- Active, Paused, Completed, and Abandoned are Owner-chosen Project states. An Active Project’s health is derived as Actionable, Waiting, or Stalled.
- Before completing a Project that still has unfinished Actions, the Owner must explicitly discard each remaining Action, move it to another Project, or make it standalone.
- A Project or standalone Action belongs to at most one Area; an Action within a Project inherits the Project’s Area. An Action may require multiple Execution Contexts, all of which must be available for execution.
- V1 supports Calendar Cadence and Completion Cadence Routines, each with skip-missed or carry-one Missed-Occurrence Policy. Several missed dates never create a duplicate backlog.

### 4. Propose, adjust, and confirm a realistic plan

- The planner recommends rather than decides. The Owner reviews an explainable Plan Proposal, reorders or removes Actions, may add another eligible Action, and explicitly confirms the Daily Plan.
- Representative fixtures exercise every required signal: Deadlines, Importance, Estimated Duration, Energy Demand, Execution Contexts, neglect, available capacity, and Capacity Buffer. Explanations say why an Action was included, omitted, or ordered without exposing an opaque numerical priority score.
- An optional weekly Energy Profile has per-day overrides and defaults to medium across the Availability Window. Energy matching influences ordering as a soft preference; unavailable time belongs outside the Availability Window or in a Busy Period.
- A read-only 14-day Capacity Forecast identifies likely constraint risks and Capacity Conflicts without creating future Daily Plans.
- The Owner may explicitly confirm a Daily Plan that still has a Capacity Conflict. The risk remains visible and Replan Proposals continue to address it.
- A passed real Deadline becomes a historical Missed Deadline. The app neither moves it automatically nor relabels it as generic overdue work; the Commitment remains active until completed, discarded, or factually corrected.

### 5. Execute and adapt under Owner control

- Execution provides start, interrupt, resume, and complete controls and permits at most one Current Action. Starting another requires the current Action to be completed or interrupted.
- An Interrupted Action retains its Daily Plan position and elapsed focused time. Completion may save or discard Actual Duration.
- The explicit incomplete outcomes are interrupt, defer, and discard; there is no separate domain-level “stop.” Deferral occurs only through a confirmed Replan Proposal, while a Discarded Action remains visible in history as an intentional outcome.
- An Action overrun or shortened remaining availability creates a Capacity Conflict and an explainable Replan Proposal. The confirmed Daily Plan is unchanged until the Owner adjusts or accepts the proposal; no trigger ever defers work automatically.

### 6. Close the day and review the system

- Daily Review presents every unfinished Action and requires an explicit choice: complete, return to the plannable pool, defer with a Preferred Day, discard, or pause its Project where applicable. Nothing rolls into tomorrow automatically.
- Daily Review may be postponed without blocking capture or execution, but a new Daily Plan cannot be confirmed until the previous plan is closed.
- Weekly Review is exception-focused. It surfaces unresolved Inbox Entries, Stalled Projects, Waiting or Paused Projects needing reconsideration, Neglected Actions, upcoming or Missed Deadlines, Capacity Conflicts, and missed or upcoming Routine occurrences. Healthy Projects remain collapsed but inspectable.
- The Owner resolves or explicitly acknowledges each Weekly Review exception. Review completion is recorded but never blocks ordinary app use.

### 7. Add the optional Time Block Calendar without weakening the core

- The complete productivity loop works with manual Availability Windows and no Calendar Source.
- When enabled, the built-in Calendar lets the Owner create, move, and delete private Time Blocks, which expose occupied time to Personal Productivity as Busy Periods.
- Action Slots appear alongside Time Blocks but remain flexible planning projections, never calendar entries. The Owner may move an Action Slot; changing Estimated Duration on its Action regenerates the slot rather than allowing direct resizing. Fixed Time Blocks win on overlap.
- A new Busy Period can create a Capacity Conflict and Replan Proposal under the same confirmation rules as the calendar-free journey.
- Optional on-device reminders cover upcoming Time Blocks, approaching Deadlines, and due Daily or Weekly Reviews. Notification content is generated locally from encrypted Owner data.

### 8. Prove local-first trust and recoverability

- The complete core loop runs with the network disabled. Forced termination during capture, Current Action execution, and Daily Review preserves committed changes, elapsed time, and review progress across cold offline relaunch without waiting for synchronization.
- Cross-device acceptance synchronizes offline capture and completion, merges independent edits automatically, and preserves competing edits for explicit Owner resolution. User-visible history remains available and undo creates compensating operations.
- If two offline devices each start a different Current Action, both execution intervals survive synchronization. The Owner chooses which remains current; the other becomes Interrupted unless explicitly completed or discarded.
- An authorized device can approve a new device; the Recovery Key provides the alternative authorization path.
- The Owner can produce a provider-independent plaintext export containing structured data, readable documents, and original attachments, plus an exact encrypted backup that restores state and history.
- Trash supports restore and explicitly confirmed permanent deletion. Permanent deletion removes readable content from synchronized active state; immutable encrypted backups may retain earlier content until those backups are deleted.

### 9. Prove usable breadth

- Every core capability is available at phone and desktop sizes. Layouts emphasize phone capture and execution and desktop planning and review without creating capability-exclusive form factors.
- The full core loop is accepted with keyboard-only operation and a screen reader, alongside usable focus order, text scaling, reduced motion, high contrast, and touch targets.
- ADR 0006 performance budgets apply throughout capture, planning, completion, and review and never depend on synchronization latency.

### Explicit v1 non-goals

- External Google, Apple/CalDAV, Outlook, or HEY Calendar Source adapters; shared Events, invitations, and a full calendar replacement.
- Collaboration, permissions, teams, or multiple Owners inside Personal Productivity.
- Goals, recursive Projects, arbitrary tags, nested Areas, general knowledge management, backlinks, wiki or graph features, publishing, and collaborative editing.
- AI features or AI-dependent behavior, streaks, points, leaderboards, productivity scores, shame-based overdue language, and variable-reward engagement mechanics.
- Email ingestion, voice transcription, OCR, browser clipping, email or SMS reminders, and server-generated plaintext notification content.
- Facebook or Instagram sign-in unless later evidence establishes sufficient demand; locally stored passwords and SSH-certificate Owner sign-in.
- A local-only enrollment mode or later local-only-to-synchronized migration; self-hosting, peer-to-peer synchronization, multiple backend choices, and anonymous ownership.
- Native Linux or Android delivery in v1; production implementation beyond bounded prototypes that resolve map decisions.

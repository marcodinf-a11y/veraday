# Establish the adherence-focused visual language

Type: `prototype`
Status: `resolved`
Blocked by: 01

## Question

What visual system, interaction character, motion, density, accessibility rules, and completion feedback make the agreed v1 journeys fast, beautiful, and delightfully habit-forming without manipulative retention mechanics?

## Answer

V1 uses an adherence-focused visual language whose emotional posture is a **calm operational companion**: candid without judgment, serious without severity, and warm through careful craft rather than cheerleading. It makes reality legible, then returns agency through one clear next choice. It must never become a gamified coach, cozy journal, clinical surveillance dashboard, or source of streak pressure.

The Owner accepts this as the v1 baseline while retaining a nonspecific sense that something may not yet fit. That concern is deliberately not guessed into a requirement. The later integrated high-fidelity interaction prototype must test this language through continuous journeys and reopen only the specific decisions that evidence makes questionable.

### Visual character

- The shared material character is **editorial neo-brutalism**: warm mineral canvases, dark ink, flat semantic color, strong typographic proportion, firm 1–2 px borders, mostly square or lightly rounded geometry, and selective hard offset shadows.
- Neo-brutalist emphasis belongs on the Current Action, proposals, modal surfaces, and decisive controls. Heavy outlines, sticker graphics, novelty color clashes, deliberately awkward layout, glass effects, gradients, and decorative ornament do not define the system.
- A **continuity line** is the signature motif. It traces the Owner's path through capture, planning, execution, and review; organizes Plans and relationships; marks the Current Action; and may settle into a check on completion. It stays open-ended rather than becoming a ring, score, or streak.
- A humanist sans carries Actions, controls, metadata, explanations, and numerals. A restrained editorial serif appears only at temporal and reflective landmarks such as the day heading, Daily Review, and Weekly Review. Time and capacity use tabular numerals.
- Color is scarce and semantic: ink-blue marks current focus and the primary action; evergreen means completed or safely resolved; amber means attention or a Capacity Conflict; restrained red is reserved for destructive choices and genuine failures. Missed Deadlines are not rendered as shame. Every state also has a label, shape, or icon.
- Icons use simple geometric silhouettes, mostly 2 px strokes and squared terminals. Consequential actions retain text labels; checks mean completion only. There are no emoji, mascots, trophies, productivity illustrations, or decorative icon clouds.
- Light and dark themes are equal expressions of the same semantic tokens. The app follows the system preference by default and provides an Owner override. High-contrast mode remains a separate adaptation rather than another aesthetic theme.

### Density and responsive character

- Density responds to the workflow while the tokens and interaction grammar remain stable.
- Capture is minimal. Inbox processing is moderate and handles one Entry at a time. Planning and Calendar are dense and expose simultaneous constraints. Execution is sparse and Current-Action-first. Daily Review is moderate and sequential. Weekly Review is exception-dense while healthy work stays collapsed. Settings and history use compact conventional forms and tables.
- Desktop earns simultaneous context. Phone preserves every capability through deliberate sequencing rather than miniaturizing desktop layouts. Execution shows the Current Action before the surrounding Plan; phone Planning shows the proposal before supporting constraints.

### Interaction and feedback

- Every surface has one visually dominant next action while consequential alternatives remain plainly named. Interrupt, defer, discard, accept a conflict, and other commitment-changing outcomes may not hide behind ambiguous icons, swipes, or gestures.
- Capture asks for almost nothing; planning reveals detail as needed; execution suppresses unrelated inventory; reviews expand exceptions. Confirmation is proportional to consequence and reversibility.
- The interface foregrounds the Commitment, not measurement. The Current Action title dominates elapsed time. Daily progress is factual language such as “2 of 5 complete,” never a percentage target, completion ring, score, trend, streak, or comparison with yesterday.
- Completion feedback provides quiet closure proportional to consequence. An ordinary Action resolves with a crisp check-and-settle transition. Completing the Current Action also resolves elapsed time, closes its surface, and exposes the next deliberate choice. Project and review completion may use a brief whole-view transition.
- Motion normally lasts about 150–250 ms, never delays persistence or the next action, and becomes an immediate state change plus concise confirmation under reduced motion. There is no confetti, praise copy, random reward, escalating celebration, or default sound.

### Accessibility floor

- Every v1 journey meets WCAG 2.2 AA, with the stronger AAA focus-appearance rule adopted as a product constraint.
- Every interactive target is at least 48×48 logical pixels: 48 CSS pixels on the web and 48 dp or the platform-equivalent unit on native surfaces. The visible glyph may be smaller when padding preserves the full target.
- The complete loop supports keyboard, screen reader, logical reading and focus order, 320 CSS-pixel reflow, 200% text scaling, reduced motion, high contrast and forced colors.
- Important controls retain visible labels. Meaning is never color-only, hover-only, drag-only, gesture-only, or motion-only. Errors and conflicts are announced without unexpectedly moving focus.
- ADR 0006 remains binding: visible input feedback within 100 ms, common navigation and saved changes within 200 ms, 60 fps common interactions, and no waiting for synchronization.

### Prototype evidence

- [Visual-direction comparison and agreed Continuity Desk synthesis](../assets/visual-language-prototype/index.html) — Day Ledger, Operations Rail, Focus Field, and the editorial neo-brutalist synthesis, responsive at phone and desktop widths.
- [V1 workflow visual references](../assets/visual-language-prototype/workflows.html) — Capture, Inbox Processing, Planning, Execute and Replan, Daily Review, Weekly Review, and Time Block Calendar in responsive light and dark themes.
- [Prototype run instructions](../assets/visual-language-prototype/README.md).

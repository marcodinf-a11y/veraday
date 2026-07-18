# Veraday

**Plan the day you actually have.**

Veraday is a local-first personal productivity app for turning commitments into a realistic daily plan. It brings capture, planning, focused execution, adaptation, and review into one deliberate loop—without streaks, scores, shame, or opaque AI prioritization.

> Veraday is currently in product and architecture design. The repository contains the accepted v1 journeys, architectural decisions, and interactive visual prototypes; it does not yet contain the production application.

## What Veraday is for

Veraday helps one owner:

- capture thoughts immediately, including while offline;
- turn inbox entries into concrete actions, projects, reference, or trash;
- build an explainable plan around real availability, deadlines, energy, and capacity;
- focus on one current action and adapt when the day changes;
- close each day deliberately instead of silently rolling unfinished work forward;
- review exceptions before commitments become invisible; and
- optionally see flexible action slots alongside private time blocks.

The planner recommends; the owner decides. Every consequential change remains visible and requires explicit confirmation.

## Product principles

- **Local first:** the complete core workflow remains useful offline.
- **Owner agency:** proposals are explainable and never mutate commitments silently.
- **Realistic capacity:** plans account for available time, interruptions, and uncertainty.
- **Privacy by design:** owner content is intended to remain end-to-end encrypted.
- **Calm adherence:** the interface supports sustained use through speed and clarity, not gamification.
- **Accessible by default:** v1 targets WCAG 2.2 AA, strong focus appearance, and 48×48 CSS-pixel interactive targets.

## Visual language

Veraday uses a calm, editorial neo-brutalist visual system: warm mineral surfaces, firm borders, restrained semantic color, and a continuity line connecting capture, planning, execution, and review. The current commitment—not metrics—stays visually dominant.

The throwaway HTML prototype covers the visual direction and seven responsive workflow states:

```bash
python3 -m http.server 4173 \
  --directory .scratch/productivity-v1-wayfinder/assets/visual-language-prototype
```

Then open:

- <http://localhost:4173/> for the visual-direction comparison;
- <http://localhost:4173/workflows.html> for Capture, Inbox Processing, Planning, Execute and Replan, Daily Review, Weekly Review, and Time Block Calendar.

## Project status

The current work is mapping the decisions needed for an implementation-ready v1. The next major gate is proving whether Avalonia can meet the browser/PWA, offline, accessibility, and performance requirements before the production client architecture is finalized.

Start with:

- [v1 acceptance journeys](.scratch/productivity-v1-wayfinder/issues/01-define-the-v1-vertical-slice.md)
- [visual-language decision](.scratch/productivity-v1-wayfinder/issues/02-establish-the-visual-language.md)
- [Wayfinder map](.scratch/productivity-v1-wayfinder/map.md)
- [domain language](CONTEXT.md)
- [architectural decisions](docs/adr/)
- [context map](CONTEXT-MAP.md)

## Repository layout

```text
.
├── .scratch/productivity-v1-wayfinder/  # Decision map, tickets, and prototypes
├── calendar/                            # Calendar bounded-context language
├── docs/adr/                            # Architectural decision records
├── docs/research/                       # Technical investigations
├── CONTEXT.md                           # Personal Productivity domain language
└── CONTEXT-MAP.md                       # Bounded-context relationships
```

## Scope

V1 is a private, single-owner productivity system. Collaboration, teams, goals, recursive projects, general knowledge management, shared calendars, and AI-dependent planning are intentionally outside its first release.

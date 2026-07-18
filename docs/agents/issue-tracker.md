# Issue tracker: Local Markdown

Issues and planning maps for this repository live as Markdown files in `.scratch/`.

## Conventions

- One effort per directory: `.scratch/<effort>/`
- The PRD, when present, is `.scratch/<effort>/PRD.md`
- Implementation issues are `.scratch/<effort>/issues/<NN>-<slug>.md`, numbered from `01`
- Triage state is recorded as a `Status:` line near the top of each issue file
- Comments and conversation history append under a `## Comments` heading

## Publishing and fetching

When a skill says to publish to the issue tracker, create a file under `.scratch/<effort>/`, creating the directory if needed. When a skill says to fetch a ticket, read the referenced file; users normally identify it by path or issue number.

## Wayfinding operations

- **Map**: `.scratch/<effort>/map.md` contains the destination, notes, decisions so far, fog, and out-of-scope work.
- **Child ticket**: `.scratch/<effort>/issues/NN-<slug>.md` contains one question. A `Type:` line records `research`, `prototype`, `grilling`, or `task`; a `Status:` line records `open`, `claimed`, or `resolved`.
- **Blocking**: a `Blocked by: NN, NN` line lists prerequisite tickets. A ticket is unblocked when every listed ticket is resolved.
- **Frontier**: scan the effort's `issues/` directory for open, unblocked, unclaimed tickets; first by number wins.
- **Claim**: set `Status: claimed` before beginning work.
- **Resolve**: append the answer under `## Answer`, set `Status: resolved`, and append a gist plus link to the map's `## Decisions so far` section.

# Context Map

## Contexts

- [Personal Productivity](./CONTEXT.md) — turns the owner’s private commitments into realistic daily execution
- [Calendar](./calendar/CONTEXT.md) — manages exact-time commitments and eventually coordinates shared time with other people

## Relationships

- **Calendar → Personal Productivity**: The optional built-in Calendar is one Calendar Source that exposes occupied time as Busy Periods; external calendar adapters may satisfy the same interface.
- **Personal Productivity → Calendar**: Personal Productivity may display flexible Action Slots alongside calendar entries and link an Action to one, without exposing private productivity content to calendar participants.

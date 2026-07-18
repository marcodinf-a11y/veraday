# Calendar

This context manages the owner’s exact-time commitments and will eventually support coordinating shared time with other people.

## Language

**Time Block**:
A fixed start-to-end commitment recorded in the app’s calendar that reserves the owner’s time.
_Avoid_: Event, Action Slot

**Event**:
An exact-time commitment coordinated by an organizer with one or more Participants and explicit invitation and visibility semantics.
_Avoid_: Time Block, Action Slot

**Participant**:
A person invited to an Event whose access is limited to that Event’s permitted calendar information.
_Avoid_: Productivity owner, teammate

# Investigate the operation-log synchronization protocol

Type: `research`
Status: `resolved`
Blocked by:

## Question

Which versioned operation-log, cursor, acknowledgement, retry, idempotency, compaction, and conflict-preservation design best satisfies the agreed local-first behavior over a transport-neutral seam with SignalR as the v1 adapter?

## Answer

Use a per-Owner encrypted relay log with a transport-neutral, cursor-based request/response contract. Each local replica assigns a contiguous `(ReplicaId, ReplicaSequence)` operation identity and causal dot; the backend assigns an account-scoped monotonic `RelaySequence` only after durable first acceptance. Relay order is solely for delivery and never selects a semantic winner.

The client owns a deep synchronization module. Its transport port exposes one bounded `Exchange` operation plus opaque checkpoint/blob transfer; SignalR and an in-memory test adapter satisfy that port. The SignalR adapter may send a lossy `relay advanced` hint, but launch, reconnect, network/visibility changes, and manual retry all resume from durable cursors. No correctness state lives in a SignalR connection or hub.

The durable state machine distinguishes three milestones:

1. **Published:** the backend transactionally deduplicates an immutable `OperationId` plus fingerprint, appends it, and returns its `RelaySequence`. A lost reply is retried with identical bytes and receives the original receipt.
2. **Received:** a replica stores a contiguous relay page and advances `ReceivedThrough` in the same local transaction.
3. **Applied:** it decrypts, validates, upcasts, and deterministically reduces contiguous operations, then advances `AppliedThrough` with projections, conflicts, history, and deduplication state in the same transaction. Only this monotonic acknowledgement can make data eligible for compaction.

Delivery is therefore at least once, while operation effects are observed once through immutable identities, fingerprints, contiguous cursors, and atomic local application. Transient failures retry with bounded batches, exponential backoff, and jitter; authentication expiry, retired device, incompatible versions, identity/fingerprint mismatch, and corrupt ciphertext are explicit permanent states that never discard unpublished local work.

Protocol, payload, checkpoint, and cryptographic versions remain separate. Unsupported payloads may be durably received but stop the contiguous apply cursor and require upgrade. Clear routing and compatibility metadata must be integrity-bound by the cryptographic envelope chosen in “Investigate the end-to-end encryption and key lifecycle.”

Encrypted operation bodies use dotted causal context and domain-specific pure reducers. Independent edits commute; causally later edits supersede what they observed; genuinely concurrent assignments, delete-versus-edit, incompatible lifecycle changes, competing reorders, and violated single-value invariants create explicit multi-value conflict sets. `Current Action` conflicts preserve both execution intervals. Resolution and undo are new causal/compensating operations; neither rewrites history. Server arrival time and wall clocks never resolve product conflicts.

An authorized, caught-up replica may create an encrypted, locally restore-tested checkpoint containing current state, causal summaries, tombstones, unresolved conflicts, retained Owner-visible history, and attachment reachability. Relay entries through cut `C` may be pruned only after every active authorized device acknowledges `AppliedThrough >= C` or the Owner explicitly retires it. Devices never expire merely for being offline; a retired device cannot upload old work and must re-enroll. New or reset replicas restore a compatible checkpoint and then pull its tail.

The evidence and complete recommended contract are in [Operation-log synchronization protocol research](../assets/operation-log-sync-protocol-research.md). The decision surfaces two follow-ups: validate the state machine under deterministic failure, then define every v1 domain operation and its conflict/compensation policy after Time Block Calendar behavior is settled.

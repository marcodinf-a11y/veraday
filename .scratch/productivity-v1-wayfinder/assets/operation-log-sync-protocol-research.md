# Operation-log synchronization protocol research

## Question

Which versioned operation-log, cursor, acknowledgement, retry, idempotency, compaction, and conflict-preservation design best satisfies the agreed local-first behavior over a transport-neutral seam with SignalR as the v1 adapter?

## Constraints established by this repository

- Every local mutation commits without waiting for a network round trip, and offline work remains authoritative rather than becoming a cache ([ADR 0001](../../../docs/adr/0001-local-first-responsive-web-app.md), [ADR 0006](../../../docs/adr/0006-enforce-local-first-performance-budgets.md)).
- Independent concurrent edits merge automatically; competing edits remain visible for Owner resolution; wall-clock last-write-wins is forbidden; undo appends a compensating operation; compaction must preserve meaningful history ([ADR 0001](../../../docs/adr/0001-local-first-responsive-web-app.md)).
- The backend relays encrypted Owner content and may see only the metadata needed to authenticate, route, and operate synchronization ([ADR 0003](../../../docs/adr/0003-end-to-end-encrypt-owner-content.md)).
- A device may remain offline indefinitely. Enrollment is online, but ordinary use is not ([ADR 0007](../../../docs/adr/0007-require-online-enrollment-for-v1.md)).
- The v1 acceptance journey includes offline writes on multiple devices, independent merges, explicit resolution of competing `Current Action` starts, durable history, compensating undo, new-device bootstrap, backup, and restore ([vertical-slice decision](../issues/01-define-the-v1-vertical-slice.md)).

## Primary-source evidence

| Evidence | Design consequence |
| --- | --- |
| SignalR automatic reconnect is opt-in, does not retry initial connection failures, and can eventually enter `Closed`; the repository's feasibility probe observed exactly that terminal path. [Microsoft .NET client guidance](https://learn.microsoft.com/en-us/aspnet/core/signalr/dotnet-client?view=aspnetcore-10.0#automatically-reconnect) | Correctness cannot depend on a live SignalR connection, connection ID, or in-memory hub state. Every reconnect must resume from durable cursors. |
| ASP.NET Core SignalR hubs are transient. [Microsoft hub guidance](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubs?view=aspnetcore-10.0#create-and-use-hubs) | The authoritative log, deduplication index, acknowledgements, and checkpoints belong in durable backend storage behind the hub. |
| CouchDB's replication protocol resumes from checkpoints, reads a changes feed using `since`, and recommends bounded batches. [Apache CouchDB replication protocol](https://docs.couchdb.org/en/stable/replication/protocol.html) | Use a per-Owner ordered feed, opaque resumable cursor, bounded pages, and explicit checkpoint recovery rather than connection-relative delivery. |
| IndexedDB read/write transactions are atomic, roll back on abort, serialize overlapping writers, and offer a `strict` durability hint. [IndexedDB 3.0](https://www.w3.org/TR/IndexedDB/#transaction-construct) | Allocate operation numbers, append the outbox record, update projections, ingest remote entries, and advance cursors only in local transactions. Multiple tabs may share one replica safely. |
| An idempotent request can be retried after losing the response without changing its intended effect. [RFC 9110 §9.2.2](https://www.rfc-editor.org/rfc/rfc9110.html#name-idempotent-methods) | Upload retries must reuse immutable operation identities and content fingerprints; the server returns the first receipt instead of appending a duplicate. |
| Dotted version vectors distinguish causal succession from concurrency without relying on wall clocks. [Preguiça et al., Dotted Version Vectors](https://arxiv.org/abs/1011.5808) | Put a causal dot and compact causal context inside each encrypted operation body so clients can preserve true competitors. |
| Automerge demonstrates the useful product distinction: edits to independent locations merge, while concurrent assignments retain all conflicting values for inspection. [Automerge conflict documentation](https://automerge.org/docs/reference/documents/conflicts/) | Use deterministic, domain-specific operation reducers plus multi-value conflict sets; do not turn server arrival order into a semantic winner. |

## Recommendation

Adopt a **per-Owner encrypted operation relay log** with two independent orders:

1. Each local replica allocates a contiguous `ReplicaSequence`; `(ReplicaId, ReplicaSequence)` is the immutable `OperationId` and causal dot.
2. On first durable acceptance, the backend allocates an account-scoped monotonically increasing `RelaySequence` and returns it as the operation's publication receipt.

`RelaySequence` is only delivery order. It never expresses causality, recency, priority, or a merge winner.

The client owns a deep synchronization module. Its small transport port exchanges durable facts; a SignalR adapter and deterministic in-memory adapter satisfy that port. SignalR invokes request/response exchanges and may send a lossy `relay advanced` wake-up hint. Launch, visibility/network changes, manual retry, and reconnect all run the same cursor-based exchange, so a missed or duplicated hint cannot lose data.

## Versioned logical contract

The logical contract is independent of SignalR serialization. V1 may encode its DTOs with SignalR JSON; encrypted blobs are transferred outside the operation page. The contract contains:

```text
SyncRequest
  protocolRange, capabilities, replicaId
  receiveAfter, appliedThrough
  outbound[]                    // bounded by count and encoded bytes
  requestedOperationCount, requestedByteCount

SyncResponse
  negotiatedProtocolVersion, relayHighWater
  publicationReceipts[]
  operations[]                  // contiguous RelaySequence values after receiveAfter
  hasMore
  checkpointRequired?           // when receiveAfter precedes the retention floor
  retryAfter?, permanentError?
```

The external transport port needs one `Exchange` operation for this contract plus opaque checkpoint/blob upload and download operations. The deep synchronization module, not callers or the SignalR adapter, owns batching, retry, cursors, acknowledgement, checkpoint recovery, and status transitions.

Version these concerns separately:

- `ProtocolMajor`/`ProtocolMinor` cover the exchange contract. Major mismatch is a permanent `UpgradeRequired`; minor changes are additive and negotiated.
- `PayloadSchemaVersion` and `MinimumReaderVersion` accompany each sealed operation. They reveal compatibility, not operation type or Owner content.
- `CheckpointSchemaVersion` versions snapshot decoding.
- Cryptographic suite and key epoch remain the encryption ticket's decision. Clear routing/version fields must be integrity-bound to the ciphertext by that design.

Never reuse field numbers or enum values. A client may durably receive an unknown payload but must stop its contiguous apply cursor before it, surface `UpgradeRequired`, and retain later bytes without interpreting them.

## Durable local and server state

Each replica persists:

- a stable random `ReplicaId` bound to an authorized device/local data store;
- `NextReplicaSequence`, allocated transactionally across tabs;
- immutable local and received operations keyed by `OperationId`, with optional `RelaySequence`;
- the unpublished outbox and publication receipts;
- `ReceivedThrough` and `AppliedThrough` cursors;
- projections, causal summaries, unresolved conflict sets, tombstones, and retained Owner-visible history;
- checkpoint and attachment-transfer state.

The backend persists, per Owner:

- the append-only relay entries keyed by `RelaySequence`;
- a uniqueness index on `(ReplicaId, ReplicaSequence)` with an immutable envelope fingerprint;
- the next expected sequence for every active replica;
- every active device's monotonic `AppliedThrough` acknowledgement;
- active encrypted checkpoints, retention floor, device retirement state, and opaque encrypted blobs.

One browser storage installation is one replica; all of its tabs share that identity and allocate operation numbers in an IndexedDB transaction. A leader tab is an optimization only. If two tabs synchronize concurrently, server deduplication and monotonic cursors preserve correctness.

## Commit, exchange, and acknowledgement state machine

1. **Local commit:** in one strict local transaction, allocate the next `ReplicaSequence`, seal and append the immutable operation, apply its deterministic reducer to local projections/conflicts/history, and add it to the outbox. Only then report the saved change to the UI.
2. **Push:** send a bounded prefix of the outbox. The server accepts only the next contiguous sequence for that replica, transactionally deduplicates existing operations, appends new envelopes, and commits before replying.
3. **Publication acknowledgement:** the receipt maps `OperationId` to `RelaySequence`. If the response is lost, retrying the same bytes returns the same mapping. Reusing an ID with a different fingerprint is a permanent integrity error.
4. **Pull:** request entries strictly after `ReceivedThrough`. Pages contain contiguous relay sequences. Store the page and advance `ReceivedThrough` atomically; never infer progress from a SignalR delivery or `relayHighWater`.
5. **Apply:** decrypt, validate, upcast, and reduce entries in relay order. Atomically update projections, conflict sets, history, deduplication state, and `AppliedThrough`. Seeing the replica's own already-applied operation verifies its fingerprint and attaches the receipt; it does not reapply the effect.
6. **Applied acknowledgement:** send the highest contiguous `AppliedThrough`. The backend persists only monotonic increases. This acknowledgement alone participates in compaction.

These are three different milestones: **published**, **received**, and **applied**. Collapsing them would allow a stored-but-unreadable operation to be pruned.

Network delivery is at least once; observable operation effects are once because IDs, fingerprints, contiguous cursors, and local transactions make every replay idempotent. Timeouts, disconnects, transient server failures, and throttling retry the same request with exponential backoff and full jitter. Authentication expiry, retired device, protocol incompatibility, ID/fingerprint mismatch, and corrupt ciphertext are explicit non-retryable states; unpublished local work remains intact.

## Causality, merge, conflicts, history, and undo

The sealed operation body contains its dot, a compact dotted-version-vector context, semantic operation type/version, target, immutable arguments, and any referenced prior operations. Wall-clock time is display metadata only.

Reducers are pure and deterministic:

- independent entity or field edits commute;
- set membership uses observed add/remove semantics;
- ordered collections use stable element identities and deterministic position operations;
- causally later assignments supersede observed values;
- concurrent assignments, delete-versus-edit, incompatible lifecycle changes, concurrent reorders of one element, and violated single-value invariants create an explicit multi-value conflict set;
- resolution is another operation whose causal context observes every chosen/rejected competitor;
- competing `Current Action` starts preserve both execution intervals and project the required Owner-resolution state;
- undo appends a domain-specific compensating operation referring to the original operation and never deletes or rewrites it.

The operation catalog must declare the reducer and compensating behavior for each v1 mutation. A generic CRDT library or blanket last-write-wins policy cannot decide product meaning.

## Checkpoints and compaction

An authorized replica that has applied through cut `C` may produce an encrypted, locally restore-tested checkpoint containing:

- normalized current state and derived-state rebuild inputs;
- causal summaries and retired-replica floors;
- tombstones and every unresolved conflict;
- the Owner-visible semantic history and data required to create permitted compensating operations;
- attachment manifests/reachability and schema/key metadata.

The backend may activate that checkpoint and prune relay entries at or before `C` only when:

1. the checkpoint upload is complete and its creator has verified a download/decrypt/restore round trip;
2. every active authorized device has acknowledged `AppliedThrough >= C`; and
3. each non-acknowledging device has instead been explicitly retired by the Owner.

There is no time-based automatic retirement: an indefinitely offline active device blocks the safe cut. Retirement warns that unpublished work on that device cannot be recovered, revokes further upload under that replica identity, and allows its causal vector entry to be folded into a checkpoint floor. A returning retired device must re-enroll as a new replica.

A new or reset replica downloads the newest compatible checkpoint, validates and restores it locally, then pulls the tail after `C`. `CheckpointRequired` is explicit; the server never silently skips a pruned range. Relay compaction removes transport history, not meaningful product history. Attachment garbage collection is likewise gated by an authenticated deletion/manifest decision, a safe applied cut, and checkpoint reachability; exact encryption and deletion mechanics remain with the encryption ticket.

## Rejected alternatives

- **SignalR connection continuity as delivery state:** transient and unable to cover initial-connect failure, process death, or long offline periods.
- **Server arrival order or timestamps as last-write-wins:** deterministic but violates explicit competing-edit preservation and misrepresents causality.
- **Server-side plaintext merge:** contradicts end-to-end encryption.
- **Exactly-once transport claims:** brittle; at-least-once delivery plus idempotent durable application is the enforceable guarantee.
- **One cursor/acknowledgement:** unsafe when bytes are stored but cannot be decrypted, migrated, or applied.
- **Automatic stale-device expiry:** contradicts indefinite offline operation and can prune work a legitimate device still needs.
- **Unbounded operation retention with no checkpoint protocol:** simplest initially, but leaves new-device bootstrap and storage growth unspecified.
- **A generic whole-document CRDT:** introduces a large shallow interface, makes coarse conflicts, and cannot encode Owner-facing lifecycle invariants or compensating undo semantics.

## Decisions intentionally deferred

- The cryptographic envelope, signatures/authenticators, key epochs, Recovery Key, authorized-device proof, encrypted blob format, and key rotation belong to “Investigate the end-to-end encryption and key lifecycle.”
- The physical local database and backend store belong to the later persistence/module and hosting decisions.
- The complete v1 operation catalog and domain-specific merge/conflict matrix require a separate product decision after Time Block Calendar behavior is fixed.
- The state machine should be exercised in a deterministic failure prototype before implementation tickets are generated.

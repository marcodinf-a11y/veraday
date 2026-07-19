# End-to-end encryption and key lifecycle research

_Researched 2026-07-19 against current primary standards and first-party platform documentation._

## Decision

Use versioned, deterministic envelopes with:

- AES-256-GCM for operation, checkpoint, and attachment-record encryption.
- RFC 9180 HPKE base mode using DHKEM(P-256, HKDF-SHA256), HKDF-SHA256, and AES-256-GCM for distributing content-epoch secrets to devices and the Recovery Key.
- ECDSA P-256 device signing keys for authorization-manifest records.
- Per-Owner random content epochs; no stable account key from which future epochs can be derived.
- A narrow browser cryptography adapter over Web Crypto. Current .NET Browser WASM does not support `AesGcm`, so this cannot rely solely on `System.Security.Cryptography`.

These are design recommendations; the linked standards establish primitive behavior, not this application protocol.

## Threat model

V1 protects Owner content from:

- backend database, object-storage, log, or backup disclosure;
- service operators who do not control an authorized client;
- network observers beyond TLS;
- stolen identity-provider credentials or account sessions alone; and
- a retired device learning content written under later key epochs, provided it does not retain another active device or the Recovery Key.

V1 does not claim to protect against:

- an unlocked authorized device, compromised OS/browser/profile, or malicious browser extension;
- XSS or a malicious client update: origin script can invoke non-extractable keys and read displayed plaintext;
- an actively malicious service that ships altered client code, withholds or deletes data, or serves a valid old state;
- timing, volume, device-count, operation-size, attachment-size, and synchronization-cadence leakage;
- plaintext exports, copied Recovery Keys, or content already decrypted before retirement; or
- availability loss.

Web Crypto explicitly warns that script injection can misuse key access and that sharing key access cannot later be revoked merely because a key is non-extractable ([Web Crypto Level 2 security considerations](https://www.w3.org/TR/webcrypto/#security-developers)).

## Key hierarchy and authorization

Each installation generates two non-extractable P-256 private keys:

1. an HPKE recipient key for receiving content epochs; and
2. an ECDSA signing key for authorization records.

Public keys, a random `DeviceId`, status, and authorization lineage form a versioned, hash-chained authorization manifest. Device labels remain encrypted; the backend sees only identifiers, public keys, active/retired state, manifest generation, and signatures needed to enforce access.

Each content epoch is a fresh random 256-bit secret. It is never derived from a stable account root. For every epoch, an authorized device creates HPKE grants to every active device HPKE public key and the Recovery public key.

HPKE encrypts to a recipient public key and integrity-binds `info` and AAD; RFC 9180 defines P-256/HKDF-SHA256 and AES-GCM suite components and interoperable test vectors ([RFC 9180](https://www.rfc-editor.org/rfc/rfc9180.html)). HKDF labels must domain-separate device grants, Recovery grants, operations, checkpoints, attachments, and backups ([RFC 5869](https://www.rfc-editor.org/rfc/rfc5869.html)).

This random-epoch design matters because a retired device that knew a stable derivation root could calculate every future key. Retirement cannot erase epochs or plaintext already learned.

## Recovery Key

First enrollment generates an exportable P-256 recovery key pair locally. The private scalar is encoded as a versioned, grouped Base32 string with a key identifier and typo-detecting checksum. The public key is stored in the authorization manifest and encrypted backup; the private value never reaches the provider.

The UI must:

- show the Recovery Key once;
- require the Owner to re-enter randomly selected groups;
- offer print and password-manager copy;
- state that authentication cannot replace it; and
- state that losing all devices and the key makes content unrecoverable.

The Recovery Key is generated high-entropy key material, not a memorable password, so do not weaken it by treating a passphrase as equivalent. If a future feature accepts human-chosen passwords, use a memory-hard password KDF such as Argon2id ([RFC 9106](https://www.rfc-editor.org/rfc/rfc9106.html)). NIST recognizes offline saved recovery codes but requires only 64 random bits for account recovery; this decryption key deliberately uses a full P-256 private scalar because it protects content directly ([NIST SP 800-63B, saved recovery codes](https://pages.nist.gov/800-63-4/sp800-63b.html#saved-recovery-codes)).

Recovery on a new device still requires managed-account authentication. The Recovery Key is entered locally, imports a temporary recovery private key, decrypts retained epoch grants, and authorizes the new device. An encrypted backup may instead be restored into a new account with the Recovery Key, preserving provider independence.

An authorized device may rotate a lost Recovery Key by generating a new pair and re-granting every retained epoch to the new public key. The old key remains capable of decrypting old backups or grants already copied by an attacker.

## Authentication remains separate

Email code, Google, Apple, Microsoft, and passkeys authenticate the managed account only. They never derive, wrap, or release content keys.

Linking, testing, and revoking an authentication method requires fresh managed authentication from an authorized device. Matching email addresses never merge accounts. At least one usable method remains. Revoking a login method neither retires a device nor removes its content keys; device retirement is an explicit separate action.

WebAuthn defines public-key credentials for authentication. Its optional PRF extension can derive encryption material, but extensions may be ignored by clients or authenticators, so v1 must not depend on it ([WebAuthn Level 3](https://www.w3.org/TR/webauthn-3/)).

## Device enrollment and retirement

A new device:

1. authenticates to the managed account;
2. generates its device keys;
3. publishes a short-lived enrollment request containing its public keys and nonce;
4. shows a QR code or approximately 60-bit short authentication string derived from the account, request, key fingerprints, and expiry;
5. receives approval only after an existing device compares that value;
6. receives HPKE grants for every retained content epoch; and
7. decrypts and restore-tests the latest checkpoint before becoming active.

Approval signs the complete authorization record and transcript. A tap without QR/SAS comparison is insufficient because the relay could substitute a public key. Recovery enrollment follows the alternative Recovery Key path and creates the same resulting device record.

Retirement:

- requires fresh account authentication plus confirmation on another authorized device, or a Recovery Key flow;
- marks the device and its replica permanently retired;
- causes the server to reject its future sync uploads;
- creates a fresh content epoch granted only to remaining active devices and Recovery; and
- warns that unpublished offline work on the retired device becomes unrecoverable.

Active devices that were offline during rotation may reconnect, receive their new grant, and continue. Operations they authored offline under an older epoch remain acceptable while that device is still active. A retired device cannot upload them. This matches the resolved sync protocol's explicit retirement and compaction rules.

## Operation envelope

Serialize cryptographic structures with one protocol-defined deterministic encoding, recommended as deterministic CBOR. RFC 8949 defines deterministic encoding restrictions suitable for fingerprints and signatures ([RFC 8949 §4.2](https://www.rfc-editor.org/rfc/rfc8949.html#section-4.2)).

Clear outer fields:

```text
EnvelopeVersion
CryptoSuite
KeyEpoch
AccountRoutingId
ReplicaId
ReplicaSequence
ProtocolVersion
PayloadSchemaVersion
MinimumReaderVersion
Nonce
CiphertextLength
Ciphertext
AuthenticationTag
```

`RelaySequence` is added by the server and is not part of the client-created ciphertext. The operation fingerprint covers the exact deterministic outer envelope bytes.

AES-GCM AAD contains every clear field except ciphertext/tag and any server-assigned relay receipt. AEAD authenticates AAD without encrypting it, which is intended for routing, sequence, and protocol metadata ([RFC 5116](https://www.rfc-editor.org/rfc/rfc5116.html), [NIST SP 800-38D](https://csrc.nist.gov/pubs/sp/800/38/d/final)).

Encrypted operation plaintext contains:

- the operation ID repeated for cross-checking;
- dotted causal context;
- semantic operation type and version;
- entity identifiers and arguments;
- referenced prior operations; and
- Owner-visible and wall-clock metadata.

Use a fresh 96-bit random nonce for every operation under an epoch key and reject any detected duplicate `(epoch, nonce)`. NIST recommends 96-bit GCM IVs and requires uniqueness per key ([NIST SP 800-38D §8](https://nvlpubs.nist.gov/nistpubs/legacy/sp/nistspecialpublication800-38d.pdf)). Set a conservative per-epoch operation ceiling below the random-IV invocation limit, monitor it from operation counts, and rotate before reaching it.

Payload type, entity identity, causality, filenames, MIME types, and timestamps remain encrypted. The service still observes replica identity, sequence, versions, epoch, sizes, and timing.

## Local key storage and offline use

Store the device HPKE/signing private keys as non-extractable `CryptoKey` objects in IndexedDB. Store encrypted epoch grants beside them. On startup, decrypt grants transiently and import content epochs as non-extractable AES keys; clear raw buffers best-effort.

Web Crypto makes `CryptoKey` serializable and explicitly anticipates IndexedDB storage without exposing key material ([Web Crypto key storage](https://www.w3.org/TR/webcrypto/#key-storage)). This is defense in depth, not hardware-backed assurance.

Request persistent origin storage during enrollment and surface a durable warning if denied. The Storage Standard says buckets start best-effort, while persistent buckets cannot be cleared by the user agent without user involvement ([WHATWG Storage Standard](https://storage.spec.whatwg.org/)). User-directed site-data clearing can still delete IndexedDB ([Clear Site Data](https://www.w3.org/TR/clear-site-data/)).

The locally stored key material must permit cold offline launch and all core work without authentication, network, or Recovery Key entry. Lock-screen reauthentication may be added as a privacy control but cannot turn offline data into a disposable cache.

Microsoft documents that .NET Browser WASM does not support `AesGcm` and most platform cryptographic classes ([.NET cross-platform cryptography](https://learn.microsoft.com/en-us/dotnet/standard/security/cross-platform-cryptography), [Blazor WASM cryptography compatibility](https://learn.microsoft.com/en-us/dotnet/core/compatibility/cryptography/5.0/cryptography-apis-not-supported-on-blazor-webassembly)). Therefore the C# core depends on a small cryptographic port implemented with audited Web Crypto interop, with known-answer tests shared against the server implementation.

## Attachments

Each attachment receives:

- a random opaque `BlobId`;
- a fresh random 256-bit attachment key wrapped under the current epoch;
- fixed-size encrypted records, recommended as 1 MiB; and
- an encrypted manifest containing filename, MIME type, exact size, plaintext SHA-256, record count, and wrapped key material.

Derive an attachment content-encryption key and base nonce with HKDF-SHA256 using a random per-attachment salt and distinct domain labels. Encrypt each record with AES-256-GCM; derive its 96-bit nonce by combining the base nonce with a monotonically increasing record index. AAD binds blob ID, format version, record index, and final-record marker. Reject missing, duplicated, reordered, or truncated records.

RFC 8188 provides the standards-backed pattern for unique per-message derivation, sequence-derived record nonces, truncation detection, streaming, and random access; it also warns that headers, sizes, and timing leak information ([RFC 8188](https://www.rfc-editor.org/rfc/rfc8188.html)).

Do not expose filename/MIME type, use content-addressed clear IDs, or perform cross-Owner deduplication. Upload ciphertext records idempotently. Garbage collection requires an authenticated deletion decision, the synchronization safe cut, and checkpoint reachability.

## Backup and export

An exact encrypted backup is a provider-independent archive containing:

- format and suite manifest;
- signed authorization/key manifest and Recovery public key;
- every retained encrypted epoch grant;
- newest restore-tested encrypted checkpoint;
- required operation-log tail and Owner-visible history;
- tombstones and unresolved conflicts;
- every reachable encrypted attachment record; and
- deterministic ciphertext hashes and an archive-wide manifest hash.

It excludes identity-provider tokens and device private keys. Restore requires the Recovery Key, validates hashes, signatures, and envelopes before state replacement, restores the checkpoint, applies the tail, verifies attachment hashes, and only then reports success. An authorized device whose Recovery Key is lost must rotate and verify a new Recovery Key before relying on a newly created backup.

A plaintext export is generated entirely on an authorized device and contains:

- versioned structured JSON for current domain state and retained semantic history;
- readable Markdown or HTML documents;
- original attachment bytes with filenames; and
- a manifest of identifiers, relationships, checksums, time-zone semantics, and export version.

It excludes sync cursors, ciphertext, device credentials, and provider identifiers. The UI warns that the destination is unencrypted and verifies write completion; plaintext is never staged on the backend.

## Rotation and downgrade rules

- Normal rotation creates a new random epoch for future operations; old epochs remain for retained history.
- Device retirement immediately creates a new epoch.
- Recovery rotation re-grants all retained epochs to a new Recovery public key.
- Suspected content-key compromise requires a new epoch plus a new checkpoint under that epoch. Already copied ciphertext and keys cannot be made secret again.
- Suite migration creates a new epoch and restore-tested checkpoint under the new suite; pruning the old log still follows applied-acknowledgement rules.
- Backups remain immutable and retain whatever old-key exposure existed when created.

Cryptographic suite, envelope, payload, protocol, and checkpoint versions remain separate. Clients maintain the highest authorization-manifest generation and epoch observed locally, reject lower heads and removed suites, never silently fall back, and stop `AppliedThrough` before an unknown suite or key epoch. A new device obtains the current manifest head from its approving device.

Recovery-only bootstrap cannot fully detect a malicious server replaying an old but valid signed prefix without an external transparency or trusted-backup anchor; that is outside v1's stated threat model.

## Synchronization compatibility

This design preserves the resolved relay protocol:

- seal the deterministic operation before atomically appending it to the local outbox;
- use `(ReplicaId, ReplicaSequence)` unchanged as operation identity;
- fingerprint exact immutable envelope bytes for idempotent publication;
- integrity-bind every clear routing and compatibility field through AAD;
- durably receive unknown envelopes but stop contiguous apply before decrypt/validation failure;
- classify missing grant, unsupported suite, bad tag, fingerprint mismatch, and retired device as explicit permanent states;
- encrypt checkpoints using the same versioned envelope rules;
- keep attachment transfer opaque and independent of SignalR; and
- allow pruning only after the restore-tested checkpoint and every active device's applied acknowledgement or explicit retirement.

## Rejected alternatives

- **One stable account root deriving all future epochs:** a retired device could derive future keys.
- **Identity-provider tokens, passkeys, email codes, or matching identities as decryption authority:** breaks authentication/decryption separation.
- **Provider-held recovery escrow or password reset that reissues content keys:** violates ADR 0003.
- **One epoch forever:** prevents meaningful forward revocation and suite migration.
- **Re-encrypting immutable operation envelopes in place:** breaks synchronization fingerprints and history.
- **Clear filenames, entity IDs, operation types, causal context, or content hashes:** unnecessary metadata leakage.
- **Whole-file attachment encryption:** weak resume, range access, and truncation handling.
- **Claiming non-extractable browser keys protect against XSS:** origin script can still use them.
- **Silent crypto downgrade or treating unknown versions as transient sync failures:** risks unreadable data and downgrade attacks.

## Follow-up map implications

1. Add a bounded browser cryptography prototype proving Web Crypto P-256 HPKE interoperability, non-extractable IndexedDB key survival, Recovery Key import, attachment streaming, and exact-backup restore across target browsers.
2. Extend the planned deterministic synchronization-state-machine prototype with signed authorization manifests, enrollment interruption, epoch grants, retirement while another device is offline, unknown-suite blocking, and Recovery bootstrap.
3. Make the persistence/module decision treat the cryptographic port, authorization/key-manifest module, and encrypted local store as explicit seams; persistence must atomically commit sealed operations and survive quota/update tests.
4. Identity-provider selection may proceed using the fixed rule that the provider manages only account authentication, linked methods, fresh-auth ceremonies, and opaque device-control metadata; it never stores or derives content keys.
5. Hosting selection must support opaque immutable envelopes/blobs, transactional per-replica deduplication, mutable signed key grants/manifests, and retirement enforcement without plaintext processing.

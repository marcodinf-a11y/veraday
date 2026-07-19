# Investigate the end-to-end encryption and key lifecycle

Type: `research`
Status: `resolved`
Blocked by:

## Question

What explicit threat model, cryptographic envelope, separation between managed account authentication and content decryption, device authorization flow, linked-authentication-method security, Recovery Key design, attachment handling, export behavior, and key-rotation lifecycle can implement ADR 0003 without weakening offline or synchronization guarantees?

## Answer

Use independent random 256-bit content epochs, versioned deterministic envelopes, and separate device-authorization keys. V1 uses AES-256-GCM for content, RFC 9180 HPKE base mode with P-256/HKDF-SHA256/AES-256-GCM for distributing epoch secrets, ECDSA P-256 for signed authorization-manifest records, and a narrow Web Crypto adapter behind the platform-neutral C# core.

### Threat and trust boundary

This protects Owner content from backend or backup disclosure, service operators without an authorized client, network observers beyond TLS, stolen managed-account credentials alone, and a retired device learning content created under later epochs. It does not protect an unlocked or compromised endpoint, an XSS-capable origin, a malicious delivered client, content already decrypted before retirement, plaintext exports, metadata such as sizes/timing/device count, or service denial and withholding. A Recovery-only bootstrap also cannot detect a valid old signed state without a trusted backup or external transparency anchor; that stronger anti-equivocation guarantee is outside v1.

Managed authentication and decryption are independent authorities. Email code, Google, Apple, Microsoft, and passkeys authenticate access to the account but never derive or release content keys. Linking, testing, or revoking a method requires fresh authentication from an authorized device; matching emails never merge accounts. Revoking an authentication method neither retires a device nor removes content keys.

### Keys, devices, and Recovery

Each device creates non-extractable P-256 HPKE-recipient and ECDSA-signing keys. Public keys, random `DeviceId`, status, lineage, and monotonically versioned hash-linked records form the signed authorization manifest; human-readable device labels remain encrypted. Each content epoch is fresh randomness rather than a derivation from a permanent account root, so retirement can withhold future epochs.

An authenticated new device publishes an ephemeral enrollment request and proves its key fingerprints to an existing authorized device through a QR code or short authentication string. Approval signs the full transcript, grants all retained epochs to the new device through HPKE, and requires the new device to restore-test the latest checkpoint before activation. The alternative Recovery path produces the same device record.

The human-storable Recovery Key is a locally generated, versioned, grouped Base32 encoding of a P-256 private value with a typo-detecting checksum. Its public key is part of the signed manifest; its private value never reaches the provider. Enrollment verifies selected groups and makes unrecoverability explicit. Recovery still requires managed-account authentication. Rotation creates a new Recovery pair and re-grants every retained epoch; it cannot invalidate old backups or grants already copied.

Retiring a device is a distinct, freshly authenticated and confirmed action. It permanently retires the device and replica, makes the server reject later uploads, and creates a new random content epoch for the remaining devices and Recovery. An active device may later publish work created offline under an older epoch; a retired one may not. Retirement cannot erase keys, plaintext, or unpublished work already held by that device.

### Envelopes, local storage, and files

Deterministic CBOR is the recommended wire encoding. Every clear routing and compatibility field—including envelope/suite/epoch versions, account routing ID, replica identity and sequence, payload/minimum-reader versions, nonce, and length—is bound as AES-GCM AAD. Content type, entity identity, causal context, filenames, MIME types, and timestamps stay encrypted. `RelaySequence` remains server-assigned delivery metadata outside the client-created envelope fingerprint. Use fresh 96-bit nonces and rotate epochs conservatively before the applicable GCM invocation bound.

Browser installations persist device private keys and imported content keys as non-extractable `CryptoKey` objects in IndexedDB and request persistent origin storage. This permits cold offline launch but is defense in depth only: same-origin script can still invoke the keys, and user-cleared site data can destroy them. Because .NET Browser WASM does not support the required `System.Security.Cryptography` primitives, the C# core uses a small audited Web Crypto port with cross-platform known-answer tests.

Each attachment has an opaque random `BlobId`, a fresh 256-bit key wrapped by its epoch, and fixed-size independently authenticated records. An encrypted manifest contains its original metadata, exact length, plaintext hash, record count, and key material. HKDF domain separation plus sequence-derived record nonces and AAD covering blob ID/index/final-record state support streaming, resume, random access, and truncation detection without clear content hashes or cross-Owner deduplication.

An exact encrypted backup contains the signed authorization/key manifest, Recovery public key and encrypted epoch grants, a restore-tested checkpoint, required operation tail and semantic history, conflicts/tombstones, and all reachable encrypted attachment records with an archive integrity manifest. It excludes identity-provider tokens and device private keys and restores only after full verification with the Recovery Key. Provider-independent plaintext export is generated entirely on an authorized device as versioned structured data, readable documents, original attachments, and checksums; it is never staged on the backend.

Normal rotation, device retirement, Recovery replacement, compromise response, and suite migration create new epochs or grants without rewriting immutable operations. Old epochs remain only as long as retained history requires. Clients persist the highest authorization-manifest generation and epoch they have observed, reject downgrade, and stop contiguous application before unknown suites, missing grants, or failed authentication.

The full evidence, concrete envelope, rejected alternatives, and lifecycle rules are in [End-to-end encryption and key lifecycle research](../assets/end-to-end-encryption-key-lifecycle-research.md). The decision makes managed identity-provider and hosting selection takeable, sharpens cryptographic/authorization cases in the synchronization failure prototype, and surfaces a bounded browser-cryptography feasibility prototype.

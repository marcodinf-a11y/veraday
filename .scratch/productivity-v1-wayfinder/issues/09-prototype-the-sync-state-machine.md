# Prototype the synchronization state machine under failure

Type: `prototype`
Status: `open`
Blocked by: 05, 06

## Question

Does a deterministic transport-neutral C# model of the chosen synchronization and authorization state machines preserve every committed operation and converge across duplicate delivery, lost replies, out-of-order wake hints, forced client termination, two-tab races, unsupported payload or cryptographic versions, competing `Current Action` starts, checkpoint bootstrap, interrupted device enrollment, signed authorization-manifest changes, content-epoch grants, device retirement while another device is offline, and Recovery bootstrap; and what corrections to the protocol and key-lifecycle contracts does that evidence require?

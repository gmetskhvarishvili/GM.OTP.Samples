# Integration event catalog

The contracts that tie the OTP service to the other samples. The OTP service is asked for codes through integration events that other services publish (GM.Identity, or any service that needs a code), and it hands the generated code to GM.Notifications as an integration event of its own. It publishes through an **outbox** (written in the same transaction as the OTP challenge) and consumes through an **inbox**. These events are the only coupling between the services.

The contracts live in `GM.OTP.Sample.Application/Events/` (namespace `GM.OTP.Sample.Application.Events.*`), as in GM.Identity.Samples. Each service keeps its own copy of a contract; `[MessageIdentity("...")]` is the cross-service wire name that ties the copies together, so it must not change when a type is moved or renamed.

## Envelope

Every event is a `sealed record … : IntegrationEvent`. The base envelope carries the fields all consumers rely on:

| Field | Purpose |
|---|---|
| `EventId` | Unique id: the **idempotency key** the inbox dedups on. |
| `OccurredAtUtc` | When the event was raised. |
| `UserId` | The user the event is about; set it with an object initializer, not positionally. It becomes the outbox message's user. |

`Channel` and `ConfirmationType` are integer-valued enums (`0` = Email, `1` = SMS, `2` = WhatsApp).

## Personal data

Properties marked `[SensitiveData]` are encrypted (AES-256-GCM) wherever the event is written: outbox and inbox rows, messages on RabbitMQ, dead letters and the admin endpoints. Handlers see them decrypted. Every producer and consumer needs the same key ring, `Messaging:SensitiveData`, which the OTP, Identity and Notifications samples share.

Every host that calls `AddGMOutbox` or `AddGMInbox(configuration)` also has `ConnectionStrings:SubjectKeys`, pointing at the `subject_keys` database GM.Identity uses (`GMIdentitySampleSubjectKeys`). GM.Messaging creates the database and table at startup. Once an event names a `[DataSubject]`, its sensitive values are encrypted with that person's own key, and forgetting the person (`DELETE /admin/messaging/subject-keys/{subject}`) makes every copy unreadable (crypto-shredding). Every service that reads those values must reach the same table, so the OTP hosts point at Identity's. No OTP event names a `[DataSubject]` yet, so today the values are encrypted with the shared key ring. See GM.Messaging's README, "Personal data in events".

## Published by OTP

Routed by `ProducerTopology:Routes` in `GM.OTP.Sample.Producer.Worker/appsettings.json`. `MessageType` is the assembly-qualified type name, so it changes when the contract moves.

| Event | Wire name | Exchange / routing key | Payload (`[SensitiveData]` in **bold**) | Published by | Consumed by |
|---|---|---|---|---|---|
| `OtpGeneratedIntegrationEvent` | `otp.generated` | `gm.events` (topic) / `otp.generated` | **`Destination`**, `Channel`, `Purpose`, **`Message`** (the rendered text with the plain code) | `GenerateOtp` command handler, after storing the hashed challenge | GM.Notifications → `Send{Channel}` |

```json
{
  "MessageType": "GM.OTP.Sample.Application.Events.Otp.OtpGeneratedIntegrationEvent, GM.OTP.Sample.Application",
  "Exchange": "gm.events",
  "RoutingKey": "otp.generated",
  "Kind": "Topic"
}
```

## Consumed by OTP

Bound by `ConsumerTopology:Bindings` in `GM.OTP.Sample.Consumer.Worker/appsettings.json`. Messages a handler still fails after Wolverine's retries go to the dead-letter queue `gm.otp.dead-letter`. The consumer worker only ingests each event into the inbox (`IngestAsync`); the background worker (`GM.OTP.Sample.Worker`) handles it with an `IInboxHandler<TEvent>` that sends `GenerateOtpCommand`.

| Event | Wire name | Queue ← exchange / routing key | Payload (`[SensitiveData]` in **bold**) | Published by | Handled by |
|---|---|---|---|---|---|
| `UserConfirmationInitiatedIntegrationEvent` | `user.confirmation.initiated` | `gm.otp.user-confirmation-initiated` ← `gm.events` / `user.confirmation.initiated` | **`Subject`**, `ConfirmationType` | GM.Identity `ConfirmUserInit` | `UserConfirmationInitiatedInboxHandler` → `GenerateOtp` (purpose `ConfirmUser`) |
| `OtpRequestedIntegrationEvent` | `otp.requested` | `gm.otp.otp-requested` ← `gm.events` / `otp.requested` | **`Subject`**, **`Destination`**, `Purpose`, `Channel` | any service that needs a code | `OtpRequestedInboxHandler` → `GenerateOtp` |
| `TwoFactorChallengeIssuedIntegrationEvent` | `user.twofactor.challenge` | `gm.otp.user-twofactor-challenge` ← `gm.events` / `user.twofactor.challenge` | **`Subject`**, **`Destination`** (optional), `Channel` (default `0`) | GM.Identity, when a 2FA login needs a code | `TwoFactorChallengeIssuedInboxHandler` → `GenerateOtp` (purpose `TwoFactor`) |
| `UserPasswordUpdateInitiatedIntegrationEvent` | `user.password.update.initiated` | `gm.otp.user-password-update-initiated` ← `gm.events` / `user.password.update.initiated` | **`Subject`** (the user id), **`Destination`**, `Channel` | GM.Identity `UpdateUserPasswordInit` | `UserPasswordUpdateInitiatedInboxHandler` → `GenerateOtp` (purpose `UpdatePassword`) |

## Example chain: account confirmation

```
GM.Identity ConfirmUserInit ──(user.confirmation.initiated)──▶ OTP Consumer.Worker → inbox
                                                               OTP Worker → GenerateOtp → hashed challenge + outbox row
                                  ◀──(otp.generated)────────── OTP Producer.Worker relays the outbox
GM.Notifications ──consume──▶ Send{Channel} → the channel worker delivers the code
```

## Operating it

The API maps GM.Messaging's admin endpoints under `/admin/messaging`, open in this sample (`AllowAnonymous`):

- `/admin/messaging/outbox`: backlog, dead letters, requeue, purge for `OtpGenerated` rows.
- `/admin/messaging/inbox`: the same for the rows the consumer worker ingested.
- `/admin/messaging/subject-keys`: re-wrap after a key rotation, forget a subject.

## Delivery semantics

- **At-least-once.** The outbox publishes an event at least once; transient failures are retried, then dead-lettered.
- **Idempotent consumption.** The inbox records each `EventId` per consumer and skips duplicates, so redelivery is safe.
- **Transactional outbox.** The `OtpGenerated` row is written in the same transaction as the challenge, so no code is sent for a challenge that rolled back.

## Adding an event

1. Define a `sealed record X : IntegrationEvent` in `GM.OTP.Sample.Application/Events/`, with `[MessageIdentity("...")]` matching the other services' copies, and mark personal data `[SensitiveData]`.
2. Publishing: save it with `OutboxMessage.Create(evt)` in the command's unit of work, and add a route with its assembly-qualified `MessageType` to `ProducerTopology:Routes`.
3. Consuming: add a binding to `ConsumerTopology:Bindings`, a consumer-worker handler that calls `IngestAsync`, and an `IInboxHandler<X>` registered with `AddGMInboxHandler` in the background worker.

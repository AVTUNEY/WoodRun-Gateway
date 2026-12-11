# standard-webhooks

<img src="../../assets/plugin-icons/standard-webhooks.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Verify the signature and timestamp of an incoming webhook.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: standard-webhooks
    config:
      secret_v1: REPLACE_WITH_YOUR_SIGNING_SECRET
      tolerance_second: 300
```

Configure the sender and gateway with the same private signing secret. The sender supplies `webhook-id`, `webhook-timestamp` and `webhook-signature` with the signed body. The example allows a five-minute timestamp tolerance. A missing header or invalid signature returns `400`.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `secret_v1` | string | — |
| `tolerance_second` | integer | `300` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/standard-webhooks
```

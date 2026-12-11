# request-termination

<img src="../../assets/plugin-icons/request-termination.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Answer a matched request directly from the gateway.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: request-termination
    config:
      status_code: 503
      message: Scheduled maintenance
```

Attach this to a route during a maintenance window. The example returns a JSON message with status 503. To provide a different representation, configure `body` and `content_type` together.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `status_code` | integer | `503` |
| `message` | string | — |
| `content_type` | string | — |
| `body` | string | — |
| `echo` | boolean | `false` |
| `trigger` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/request-termination
```

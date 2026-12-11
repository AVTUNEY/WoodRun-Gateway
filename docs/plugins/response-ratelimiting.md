# response-ratelimiting

<img src="../../assets/plugin-icons/response-ratelimiting.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Meter usage reported by an upstream response header.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: response-ratelimiting
    config:
      header_name: x-usage
      limits:
        video:
          minute: 3
      policy: local
```

The example budgets three units of `video` per minute. Have the upstream return `x-usage: video=2` to charge two units. Subsequent requests are limited once the budget is exhausted. The local policy keeps independent counters on each gateway.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `header_name` | string | `"x-woodrun-limit"` |
| `limit_by` | string (`consumer`, `credential`, `ip`) | `"consumer"` |
| `policy` | string (`local`, `cluster`, `redis`) | `"local"` |
| `fault_tolerant` | boolean | `true` |
| `redis` | record | — |
| `redis.host` | string | — |
| `redis.port` | integer | `6379` |
| `redis.timeout` | integer | `2000` |
| `redis.username` | string | — |
| `redis.password` | string | — |
| `redis.database` | integer | `0` |
| `redis.ssl` | boolean | `false` |
| `redis.ssl_verify` | boolean | `false` |
| `redis.server_name` | string | — |
| `block_on_first_violation` | boolean | `false` |
| `hide_client_headers` | boolean | `false` |
| `limits` | map | — |
| `limits.<key>.second` | number | — |
| `limits.<key>.minute` | number | — |
| `limits.<key>.hour` | number | — |
| `limits.<key>.day` | number | — |
| `limits.<key>.month` | number | — |
| `limits.<key>.year` | number | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/response-ratelimiting
```

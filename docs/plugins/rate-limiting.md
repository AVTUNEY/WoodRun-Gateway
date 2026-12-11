# rate-limiting

<img src="../../assets/plugin-icons/rate-limiting.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

rate-limiting counts requests per period and rejects them with `429` once a limit is reached. Priority 910,
protocols `http`, `https`, `grpc`, `grpcs`.

## Example

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
    plugins:
      - name: key-auth
      - name: rate-limiting
        config:
          minute: 5
          hour: 100
          policy: local
consumers:
  - username: alice
    keyauth_credentials:
      - key: alice-secret
```

## Configuration

At least one period is required. A longer period cannot have a lower limit than a shorter one.

| Field | Type | Default | Description |
|---|---|---|---|
| `second`, `minute`, `hour`, `day`, `month`, `year` | number > 0 | none | Requests allowed per period. |
| `limit_by` | `consumer`, `credential`, `ip`, `service`, `header`, `path` | `consumer` | What the counters are kept per. |
| `header_name` | string | none | Header to count by, with `limit_by: header`. |
| `path` | string | none | Path to count, with `limit_by: path`. |
| `policy` | `local`, `cluster`, `redis` | `local` | Where counters live. |
| `fault_tolerant` | boolean | `true` | Keep proxying when the counter store fails. When `false`, clients get `500`. |
| `redis` | record | | Host, port, credentials, TLS and timeouts for the `redis` policy. |
| `hide_client_headers` | boolean | `false` | Do not send the rate-limit headers to the client. |
| `error_code` | number | `429` | Status when the limit is exceeded. |
| `error_message` | string | `API rate limit exceeded` | Message when the limit is exceeded. |
| `sync_rate` | number | `-1` | Seconds between syncs to Redis. `-1` is synchronous. Only with `redis`. |

When the value for `limit_by` is missing (no consumer, no header, a different path), the client IP is used.

## Policies

- **local**: counters in the gateway's memory. Fast, but each node counts on its own.
- **cluster**: counters in Postgres, shared by all nodes. Needs a database, so it is not available in DB-less mode.
- **redis**: counters in Redis, shared by all nodes. With `sync_rate` set, increments are batched.

## Response headers

On every proxied request:

```http
X-RateLimit-Limit-Minute: 5
X-RateLimit-Remaining-Minute: 4
RateLimit-Limit: 5
RateLimit-Remaining: 4
RateLimit-Reset: 19
```

When the limit is exceeded:

```http
HTTP/1.1 429 Too Many Requests
Retry-After: 19
X-RateLimit-Remaining-Minute: 0
RateLimit-Remaining: 0

{
  "message":"API rate limit exceeded",
  "request_id":"a234c7f846b5320132ab1a9a92779517"
}
```

## Differences

None known. Covered by two conformance cases, one for the `local` policy and one for `redis`.

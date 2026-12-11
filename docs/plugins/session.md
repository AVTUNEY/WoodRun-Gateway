# session

<img src="../../assets/plugin-icons/session.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Reuse an authenticated consumer identity through a session cookie.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: session
    config:
      secret: REPLACE_WITH_A_PRIVATE_SESSION_SECRET
      storage: cookie
```

Pair this with an authentication plugin such as [key-auth](key-auth.md). For a cookie-only follow-up request, configure the paired authentication plugin’s anonymous consumer fallback. On an HTTPS route, send credentials once, save the issued cookie, then send it on the next request. Supply the same private session secret on every node that accepts the cookie.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `secret` | string | Generated |
| `storage` | string (`cookie`, `woodrun`) | `"cookie"` |
| `audience` | string | `"default"` |
| `idling_timeout` | number | `900` |
| `rolling_timeout` | number | `3600` |
| `absolute_timeout` | number | `86400` |
| `stale_ttl` | number | `10` |
| `cookie_name` | string | `"session"` |
| `cookie_path` | string | `"/"` |
| `cookie_domain` | string | — |
| `cookie_same_site` | string (`Strict`, `Lax`, `None`, `Default`) | `"Strict"` |
| `cookie_http_only` | boolean | `true` |
| `cookie_secure` | boolean | `true` |
| `remember` | boolean | `false` |
| `remember_cookie_name` | string | `"remember"` |
| `remember_rolling_timeout` | number | `604800` |
| `remember_absolute_timeout` | number | `2592000` |
| `response_headers` | set of strings (`id`, `audience`, `subject`, `timeout`, `idling-timeout`, `rolling-timeout`, `absolute-timeout`) | — |
| `request_headers` | set of strings (`id`, `audience`, `subject`, `timeout`, `idling-timeout`, `rolling-timeout`, `absolute-timeout`) | — |
| `read_body_for_logout` | boolean | `false` |
| `logout_methods` | set of strings (`GET`, `POST`, `DELETE`) | `["POST","DELETE"]` |
| `logout_query_arg` | string | `"session_logout"` |
| `logout_post_arg` | string | `"session_logout"` |
| `hash_subject` | boolean | `false` |
| `store_metadata` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/session
```

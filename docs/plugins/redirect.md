# redirect

Return a redirect when a route matches.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: redirect
    config:
      location: https://example.com/new
      status_code: 302
```

Set the destination URL and the HTTP status clients should receive. The example returns a temporary redirect. Set `keep_incoming_path` when the path and query from the incoming request should be included in the destination.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `status_code` | integer | `301` |
| `location` | string | — |
| `keep_incoming_path` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/redirect
```

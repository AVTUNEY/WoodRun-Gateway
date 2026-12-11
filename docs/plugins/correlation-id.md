# correlation-id

<img src="../../assets/plugin-icons/correlation-id.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Forward a request identifier so the client and upstream can correlate their logs.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: correlation-id
    config:
      header_name: X-Request-ID
      generator: uuid
      echo_downstream: true
```

Send a request without the configured header to have WoodRun generate an ID. When a client supplies the header, WoodRun preserves its value. Set `echo_downstream` to include the same ID in the response.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `header_name` | string | `"WoodRun-Request-ID"` |
| `generator` | string (`uuid`, `uuid#counter`, `tracker`) | `"uuid#counter"` |
| `echo_downstream` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/correlation-id
```

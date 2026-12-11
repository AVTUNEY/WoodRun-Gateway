# request-size-limiting

<img src="../../assets/plugin-icons/request-size-limiting.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Reject request bodies over a configured size.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: request-size-limiting
    config:
      allowed_payload_size: 1
      size_unit: megabytes
```

Set the body size and its unit together. With the example limit, larger bodies receive `413`. Enable `require_content_length` when clients must declare their body length.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `allowed_payload_size` | integer | `128` |
| `size_unit` | string (`megabytes`, `kilobytes`, `bytes`) | `"megabytes"` |
| `require_content_length` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/request-size-limiting
```

# grpc-web

<img src="../../assets/plugin-icons/grpc-web.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Translate browser gRPC-Web calls for a gRPC upstream.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: grpc-web
    config:
      allow_origin_header: https://app.example.com
```

Point the service at a gRPC backend and expose an HTTP route to the browser. Set `allow_origin_header` to the origin serving the frontend. Server-streaming responses are buffered. A .proto file is available for methods that need JSON translation.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `proto` | string | — |
| `pass_stripped_path` | boolean | — |
| `allow_origin_header` | string | `"*"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/grpc-web
```

# grpc-gateway

<img src="../../assets/plugin-icons/grpc-gateway.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Transcode HTTP requests into gRPC calls using mappings from a protocol definition.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: grpc-gateway
    config:
      proto: /etc/woodrun/orders.proto
```

Configure a gRPC or gRPC-over-TLS service and an HTTP route for its annotated methods. Make the .proto file and its imports readable by the gateway process. Its `google.api.http` annotations supply the HTTP method and path. Reload the config after editing the file.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `proto` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/grpc-gateway
```

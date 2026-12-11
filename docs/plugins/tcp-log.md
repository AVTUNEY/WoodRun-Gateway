# tcp-log

<img src="../../assets/plugin-icons/tcp-log.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Send serialized log entries to a TCP listener.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: tcp-log
    config:
      host: 127.0.0.1
      port: 5514
```

Start a collector on the specified host and port and send traffic to the route. The listener receives newline-delimited JSON. Enable `tls` and configure `tls_sni` when the collector expects a TLS connection.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `host` | string | — |
| `port` | integer | — |
| `timeout` | number | `10000` |
| `keepalive` | number | `60000` |
| `tls` | boolean | `false` |
| `tls_sni` | string | — |
| `custom_fields_by_lua` | map | — |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/tcp-log
```

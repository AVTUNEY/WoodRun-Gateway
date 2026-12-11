# udp-log

<img src="../../assets/plugin-icons/udp-log.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Send serialized log entries as UDP datagrams.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: udp-log
    config:
      host: 127.0.0.1
      port: 5514
```

Point the plugin at a UDP collector reachable from the gateway. Send traffic through the route and inspect the collector for the JSON record. UDP has no acknowledgement, so collector outages or packet loss can leave gaps in the logs.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `host` | string | — |
| `port` | integer | — |
| `timeout` | number | `10000` |
| `custom_fields_by_lua` | map | — |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/udp-log
```

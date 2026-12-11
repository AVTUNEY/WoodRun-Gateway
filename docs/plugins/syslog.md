# syslog

<img src="../../assets/plugin-icons/syslog.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Write HTTP request logs to the node’s syslog service.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: syslog
    config:
      log_level: info
```

Make the local syslog socket available to the gateway. The plugin assigns severity according to the response status. Set `log_level` to control which entries are emitted. Stream sessions are outside this plugin’s logging coverage.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `log_level` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `successful_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `client_errors_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `server_errors_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `custom_fields_by_lua` | map | — |
| `facility` | string | `"user"` |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/syslog
```

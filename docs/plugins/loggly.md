# loggly

<img src="../../assets/plugin-icons/loggly.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Send request logs to a Loggly syslog input.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: loggly
    config:
      key: YOUR_LOGGLY_TOKEN
      tags:
        - gateway
```

Replace the example token with your Loggly customer token. Set tags to group your gateway events in Loggly. The success, client error and server error fields control the syslog severity assigned to each response.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `host` | string | `"logs-01.loggly.com"` |
| `port` | integer | `514` |
| `key` | string | — |
| `tags` | set of strings | `["woodrun"]` |
| `log_level` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `successful_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `client_errors_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `server_errors_severity` | string (`debug`, `info`, `notice`, `warning`, `err`, `crit`, `alert`, `emerg`) | `"info"` |
| `timeout` | number | `10000` |
| `custom_fields_by_lua` | map | — |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/loggly
```

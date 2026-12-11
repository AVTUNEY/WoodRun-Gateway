# file-log

<img src="../../assets/plugin-icons/file-log.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Logging](README.md#logging)

Append serialized request records to a file on the gateway node.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: file-log
    config:
      path: /tmp/woodrun-access.log
```

Grant the gateway process write access to the directory. Send a request to the configured route, then inspect the file for the request and response fields. Use `reopen` when the file must be opened again for each entry.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `path` | string | — |
| `reopen` | boolean | `false` |
| `custom_fields_by_lua` | map | — |

WoodRun rejects entries in `custom_fields_by_lua`. Leave this map empty.

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/file-log
```

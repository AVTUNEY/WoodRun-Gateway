# response-transformer

<img src="../../assets/plugin-icons/response-transformer.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Change response headers or JSON fields before sending the response to the client.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: response-transformer
    config:
      add:
        headers:
          - X-Served-By:WoodRun
```

The example adds an `X-Served-By` header when the upstream has not set it. Use `remove.headers` for headers to discard, or `replace.headers` to change values already present.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `remove` | record | — |
| `remove.json` | array of strings | `[]` |
| `remove.headers` | array of strings | `[]` |
| `rename` | record | — |
| `rename.json` | array of strings | `[]` |
| `rename.headers` | array of strings | `[]` |
| `replace` | record | — |
| `replace.json` | array of strings | `[]` |
| `replace.json_types` | array of strings (`boolean`, `number`, `string`) | `[]` |
| `replace.headers` | array of strings | `[]` |
| `add` | record | — |
| `add.json` | array of strings | `[]` |
| `add.json_types` | array of strings (`boolean`, `number`, `string`) | `[]` |
| `add.headers` | array of strings | `[]` |
| `append` | record | — |
| `append.json` | array of strings | `[]` |
| `append.json_types` | array of strings (`boolean`, `number`, `string`) | `[]` |
| `append.headers` | array of strings | `[]` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/response-transformer
```

# request-transformer

<img src="../../assets/plugin-icons/request-transformer.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Transformations](README.md#transformations)

Change the request that WoodRun forwards to an upstream service.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: request-transformer
    config:
      add:
        headers:
          - X-Gateway:WoodRun
```

The example supplies `X-Gateway` when the incoming request lacks it. Use `replace` to change an existing header. The configured operations run in remove, rename, replace, add and append order.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `http_method` | string | — |
| `remove` | record | — |
| `remove.body` | array of strings | `[]` |
| `remove.headers` | array of strings | `[]` |
| `remove.querystring` | array of strings | `[]` |
| `rename` | record | — |
| `rename.body` | array of strings | `[]` |
| `rename.headers` | array of strings | `[]` |
| `rename.querystring` | array of strings | `[]` |
| `replace` | record | — |
| `replace.body` | array of strings | `[]` |
| `replace.headers` | array of strings | `[]` |
| `replace.querystring` | array of strings | `[]` |
| `replace.uri` | string | — |
| `add` | record | — |
| `add.body` | array of strings | `[]` |
| `add.headers` | array of strings | `[]` |
| `add.querystring` | array of strings | `[]` |
| `append` | record | — |
| `append.body` | array of strings | `[]` |
| `append.headers` | array of strings | `[]` |
| `append.querystring` | array of strings | `[]` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/request-transformer
```

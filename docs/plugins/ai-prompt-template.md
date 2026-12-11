# ai-prompt-template

<img src="../../assets/plugin-icons/ai-prompt-template.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [AI gateway](README.md#ai-gateway)

Expand a named template using properties supplied by the client.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ai-prompt-template
    config:
      templates:
        - name: summary
          template: '{"messages":[{"role":"user","content":"Summarize {{text}}"}]}'
      allow_untemplated_requests: false
```

Use this on a chat route with [ai-proxy](ai-proxy.md). Send `{"messages":"{template://summary}","properties":{"text":"The store closes at six."}}` as the JSON body. With `allow_untemplated_requests: false`, clients must select a configured template.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `templates` | array of records | — |
| `templates[].name` | string | — |
| `templates[].template` | string | — |
| `allow_untemplated_requests` | boolean | `true` |
| `log_original_request` | boolean | `false` |
| `max_request_body_size` | integer | `8192` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ai-prompt-template
```

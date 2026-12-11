# ai-prompt-decorator

<img src="../../assets/plugin-icons/ai-prompt-decorator.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [AI gateway](README.md#ai-gateway)

Add messages before or after a client’s chat messages.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ai-prompt-decorator
    config:
      prompts:
        prepend:
          - role: system
            content: Answer in one short paragraph.
```

Use this on a chat route alongside [ai-proxy](ai-proxy.md). The example prepends a system instruction to each conversation. Use `prompts.append` for a message that should follow the client’s messages.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `prompts` | record | — |
| `prompts.prepend` | array of records | — |
| `prompts.prepend[].role` | string (`system`, `assistant`, `user`) | `"system"` |
| `prompts.prepend[].content` | string | — |
| `prompts.append` | array of records | — |
| `prompts.append[].role` | string (`system`, `assistant`, `user`) | `"system"` |
| `prompts.append[].content` | string | — |
| `max_request_body_size` | integer | `8192` |
| `llm_format` | string (`openai`, `bedrock`, `gemini`) | `"openai"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ai-prompt-decorator
```

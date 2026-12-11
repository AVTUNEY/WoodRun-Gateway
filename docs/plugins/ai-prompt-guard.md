# ai-prompt-guard

<img src="../../assets/plugin-icons/ai-prompt-guard.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [AI gateway](README.md#ai-gateway)

Filter chat prompts before they reach the model.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ai-prompt-guard
    config:
      deny_patterns:
        - .*internal-only.*
```

Attach the guard to the same route as [ai-proxy](ai-proxy.md). The example rejects prompts containing the literal text `internal-only`. Configure `allow_patterns` to require a match as well. The patterns are regular expressions.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `allow_patterns` | array of strings | — |
| `deny_patterns` | array of strings | — |
| `allow_all_conversation_history` | boolean | `false` |
| `max_request_body_size` | integer | `8192` |
| `match_all_roles` | boolean | `false` |
| `llm_format` | string (`openai`, `bedrock`, `gemini`) | `"openai"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ai-prompt-guard
```

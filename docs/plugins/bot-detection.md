# bot-detection

<img src="../../assets/plugin-icons/bot-detection.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Filter requests by matching the User-Agent header against bot patterns.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: bot-detection
    config:
      deny:
        - ExampleCrawler
```

Put additional User-Agent patterns in `deny` to block matching agents. With this example a request carrying `User-Agent: ExampleCrawler/1.0` is rejected. Use `allow` for exceptions to the bot rules.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `allow` | array of strings | `[]` |
| `deny` | array of strings | `[]` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/bot-detection
```

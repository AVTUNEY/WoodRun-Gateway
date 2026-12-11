# basic-auth

<img src="../../assets/plugin-icons/basic-auth.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Authenticate a consumer with an HTTP Basic username and password.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: basic-auth
    config:
      hide_credentials: true
```

Add a `basicauth_credentials` entry with a `username` and `password` under the consumer in your declarative config. Send the credentials over HTTPS, for example with `curl -u alice https://api.example.com/orders`, which prompts for the password. The `hide_credentials` setting removes the credentials before proxying.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `anonymous` | string | — |
| `hide_credentials` | boolean | `false` |
| `realm` | string | `"service"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/basic-auth
```

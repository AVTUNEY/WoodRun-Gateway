# hmac-auth

<img src="../../assets/plugin-icons/hmac-auth.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Verify requests signed with a consumer’s HMAC credential.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: hmac-auth
    config:
      algorithms:
        - hmac-sha256
      clock_skew: 300
```

Add a `hmacauth_credentials` entry with a username and shared secret under the consumer. The client sends its HMAC authorization header and a signed date within the configured clock skew. The example accepts SHA-256 signatures and allows a five-minute difference between clocks.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `hide_credentials` | boolean | `false` |
| `clock_skew` | number | `300` |
| `anonymous` | string | — |
| `validate_request_body` | boolean | `false` |
| `enforce_headers` | array of strings | `[]` |
| `algorithms` | array of strings (`hmac-sha1`, `hmac-sha256`, `hmac-sha384`, `hmac-sha512`) | `["hmac-sha1","hmac-sha256","hmac-sha384","hmac-sha512"]` |
| `realm` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/hmac-auth
```

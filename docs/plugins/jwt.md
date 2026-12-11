# jwt

Verify signed JSON Web Tokens using credentials attached to consumers.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: jwt
    config:
      claims_to_verify:
        - exp
```

Add a `jwt_secrets` credential under the consumer. With the default `key_claim_name`, the token’s `iss` identifies the credential by its key. Send the token in `Authorization: Bearer <token>`. The example also verifies the expiration claim.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `uri_param_names` | set of strings | `["jwt"]` |
| `cookie_names` | set of strings | `[]` |
| `key_claim_name` | string | `"iss"` |
| `secret_is_base64` | boolean | `false` |
| `claims_to_verify` | set of strings (`exp`, `nbf`) | — |
| `anonymous` | string | — |
| `run_on_preflight` | boolean | `true` |
| `maximum_expiration` | number | `0` |
| `header_names` | set of strings | `["authorization"]` |
| `realm` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/jwt
```

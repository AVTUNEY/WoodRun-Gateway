# oauth2

<img src="../../assets/plugin-icons/oauth2.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Issue OAuth 2.0 tokens and authenticate bearer requests.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: oauth2
    config:
      enable_client_credentials: true
      scopes:
        - orders
      hide_credentials: true
```

For the client credentials grant, use a Postgres-backed gateway, attach an `oauth2_credentials` client to a consumer and post its credentials with `grant_type=client_credentials` to the route’s `/oauth2/token` endpoint over HTTPS. DB-less mode can validate declaratively supplied tokens. Issuing a new token requires a database.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `scopes` | array of strings | — |
| `mandatory_scope` | boolean | `false` |
| `provision_key` | string | Generated |
| `token_expiration` | number | `7200` |
| `enable_authorization_code` | boolean | `false` |
| `enable_implicit_grant` | boolean | `false` |
| `enable_client_credentials` | boolean | `false` |
| `enable_password_grant` | boolean | `false` |
| `hide_credentials` | boolean | `false` |
| `accept_http_if_already_terminated` | boolean | `false` |
| `anonymous` | string | — |
| `global_credentials` | boolean | `false` |
| `auth_header_name` | string | `"authorization"` |
| `refresh_token_ttl` | number | `1209600` |
| `reuse_refresh_token` | boolean | `false` |
| `pkce` | string (`none`, `lax`, `strict`) | `"lax"` |
| `realm` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/oauth2
```

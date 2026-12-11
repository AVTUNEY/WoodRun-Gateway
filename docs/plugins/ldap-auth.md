# ldap-auth

<img src="../../assets/plugin-icons/ldap-auth.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Verify client credentials by binding to an LDAP directory.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ldap-auth
    config:
      ldap_host: directory.example.com
      ldap_port: 636
      ldaps: true
      verify_ldap_host: true
      base_dn: ou=people,dc=example,dc=com
      attribute: uid
```

Use the directory’s host, the base distinguished name and the attribute that identifies a user. This example connects over LDAPS and verifies the server certificate with the system trust store. The default HTTP authorization scheme is `ldap`.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `ldap_host` | string | — |
| `ldap_port` | integer | `389` |
| `ldaps` | boolean | `false` |
| `start_tls` | boolean | `false` |
| `verify_ldap_host` | boolean | `false` |
| `base_dn` | string | — |
| `attribute` | string | — |
| `cache_ttl` | number | `60` |
| `hide_credentials` | boolean | `false` |
| `timeout` | number | `10000` |
| `keepalive` | number | `60000` |
| `anonymous` | string | — |
| `header_type` | string | `"ldap"` |
| `realm` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ldap-auth
```

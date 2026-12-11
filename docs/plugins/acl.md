# acl

<img src="../../assets/plugin-icons/acl.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Authentication](README.md#authentication)

Restrict a route to authenticated consumers in selected groups.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: acl
    config:
      allow:
        - staff
```

Enable an authentication plugin such as [key-auth](key-auth.md) on the same route. Under each permitted consumer, add `acls: [{group: staff}]`. A consumer outside the allowed groups receives `403`. Use either an allow list or a deny list.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `allow` | array of strings | — |
| `deny` | array of strings | — |
| `hide_groups_header` | boolean | `false` |
| `always_use_authenticated_groups` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/acl
```

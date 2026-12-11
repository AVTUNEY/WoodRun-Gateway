# acme

<img src="../../assets/plugin-icons/acme.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Obtain and renew TLS certificates using the ACME HTTP-01 challenge.

## Example

Add this block at the top level of your declarative file.

```yaml
plugins:
  - name: acme
    config:
      account_email: ops@example.com
      domains:
        - api.example.com
      api_uri: https://acme-staging-v02.api.letsencrypt.org/directory
      tos_accepted: true
      storage: shm
```

Configure this plugin globally. Point the domain at the gateway and make its HTTP challenge path reachable on port 80. Replace the domain and account email with yours. The example uses a staging directory and keeps state in node memory. Choose persistent storage before relying on certificates across restarts.

## Inspect and renew certificates

With ACME configured globally, `GET /acme/certificates` on the Admin API lists stored certificates, and `GET /acme/certificates/{hostname}` inspects one. To request issuance for a domain, send `POST /acme` with a `host` field containing the hostname without a port. `PATCH /acme` starts the renewal process. For certificates you supply directly, see [Serve HTTPS locally](../proxy-protocols.md#serve-https-locally).

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `account_email` | string | — |
| `account_key` | record | — |
| `account_key.key_id` | string | — |
| `account_key.key_set` | string | — |
| `api_uri` | string | `"https://acme-v02.api.letsencrypt.org/directory"` |
| `tos_accepted` | boolean | `false` |
| `eab_kid` | string | — |
| `eab_hmac_key` | string | — |
| `cert_type` | string (`rsa`, `ecc`) | `"rsa"` |
| `rsa_key_size` | number (`2048`, `3072`, `4096`) | `4096` |
| `renew_threshold_days` | number | `14` |
| `domains` | array of strings | — |
| `allow_any_domain` | boolean | `false` |
| `fail_backoff_minutes` | number | `5` |
| `storage` | string (`woodrun`, `shm`, `redis`, `consul`, `vault`) | `"shm"` |
| `storage_config` | record | — |
| `storage_config.shm` | record | — |
| `storage_config.shm.shm_name` | string | `"woodrun"` |
| `storage_config.woodrun` | record | — |
| `storage_config.redis` | record | — |
| `storage_config.redis.host` | string | — |
| `storage_config.redis.port` | integer | `6379` |
| `storage_config.redis.timeout` | integer | `2000` |
| `storage_config.redis.username` | string | — |
| `storage_config.redis.password` | string | — |
| `storage_config.redis.database` | integer | `0` |
| `storage_config.redis.ssl` | boolean | `false` |
| `storage_config.redis.ssl_verify` | boolean | `false` |
| `storage_config.redis.server_name` | string | — |
| `storage_config.redis.extra_options` | record | — |
| `storage_config.redis.extra_options.namespace` | string | `""` |
| `storage_config.redis.extra_options.scan_count` | number | `10` |
| `storage_config.consul` | record | — |
| `storage_config.consul.https` | boolean | `false` |
| `storage_config.consul.host` | string | — |
| `storage_config.consul.port` | integer | — |
| `storage_config.consul.kv_path` | string | — |
| `storage_config.consul.timeout` | number | — |
| `storage_config.consul.token` | string | — |
| `storage_config.vault` | record | — |
| `storage_config.vault.https` | boolean | `false` |
| `storage_config.vault.host` | string | — |
| `storage_config.vault.port` | integer | — |
| `storage_config.vault.kv_path` | string | — |
| `storage_config.vault.timeout` | number | — |
| `storage_config.vault.token` | string | — |
| `storage_config.vault.tls_verify` | boolean | `true` |
| `storage_config.vault.tls_server_name` | string | — |
| `storage_config.vault.auth_method` | string (`token`, `kubernetes`) | `"token"` |
| `storage_config.vault.auth_path` | string | — |
| `storage_config.vault.auth_role` | string | — |
| `storage_config.vault.jwt_path` | string | — |
| `preferred_chain` | string | — |
| `enable_ipv4_common_name` | boolean | `true` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/acme
```

# ip-restriction

<img src="../../assets/plugin-icons/ip-restriction.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Traffic control](README.md#traffic-control)

Allow or deny client IP addresses and CIDR ranges.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ip-restriction
    config:
      allow:
        - 192.0.2.0/24
```

Replace the example documentation range with the network allowed to reach your route. Behind a load balancer, configure `trusted_ips` and `real_ip_header` for your proxy so WoodRun evaluates the intended client address.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `allow` | array of strings | — |
| `deny` | array of strings | — |
| `status` | number | — |
| `message` | string | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ip-restriction
```

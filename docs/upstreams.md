# Load balancing and health checks

Set a service’s `host` to the name of an upstream entity to distribute its traffic across that upstream’s targets. A service that points directly to a host and port can proxy traffic without a target pool.

## Run a pool locally

Start two instances of the [example echo service](getting-started.md#start-the-example-upstream), one on port 9000 and one on 9001. Save this as `woodrun.yml` and start a DB-less gateway.

```yaml
_format_version: "3.0"
upstreams:
  - name: orders-pool
    algorithm: round-robin
    targets:
      - target: 127.0.0.1:9000
        weight: 100
      - target: 127.0.0.1:9001
        weight: 100
    healthchecks:
      active:
        type: http
        http_path: /health
        timeout: 1
        healthy: {interval: 2, successes: 1}
        unhealthy: {interval: 2, tcp_failures: 1, http_failures: 1}
services:
  - name: orders
    host: orders-pool
    retries: 1
    routes:
      - name: orders
        paths: [/orders]
```

```sh
curl -i http://127.0.0.1:8000/orders/42
curl -s http://127.0.0.1:8001/upstreams/orders-pool/health
```

Stop one of the two echo processes. After a failed probe the target becomes unhealthy and requests can still reach the other process. Restart the stopped process and wait for a successful probe to see the target recover.

## Choose an algorithm

| `algorithm` | How WoodRun selects a target |
|---|---|
| `round-robin` | Distributes requests across available addresses according to their weights. |
| `consistent-hashing` | Maps a request value onto a ring. For header-based affinity, set `hash_on: header` and `hash_on_header` to the header name. |
| `least-connections` | Uses the number of active connections relative to target weight. |
| `latency` | Uses observed latency and target weight to favor faster addresses. |

A target can be an IP address or a DNS name with a port. A zero weight removes the target from selection. Use the upstream’s `host_header` when the backend expects a particular HTTP Host value.

## Failures and retries

Active checks probe targets in the background. `healthy.interval` and `unhealthy.interval` are in seconds. Configure `http_path` to point at a backend endpoint whose response reflects readiness. Passive checks use real proxy traffic. For example, setting `healthchecks.passive.unhealthy.http_statuses` to `[500, 503]` and `http_failures` to `2` counts those responses toward marking a target unhealthy. Use active checks for automatic recovery of a target taken out of rotation.

Service `retries` is the budget for additional attempts on a forwarding failure. A refusal while connecting can be retried even for a POST. After sending a request, WoodRun limits retries to eligible methods with no body. An ordinary upstream HTTP error can count toward passive health without triggering a retry of that response. See the [health endpoints](admin-api.md#upstream-health) for the local view and manual health overrides.

## DNS and discovery

WoodRun reads the hosts file and uses its DNS client for named upstreams. With the default lookup order it tries the last successful record type, then SRV, A and CNAME. To look up IPv6 addresses too, include `AAAA` in `dns_order`. DNS settings belong in `woodrun.conf`.

| Setting | Use |
|---|---|
| `dns_resolver` | Override the nameservers read from `/etc/resolv.conf`. Accepts IP addresses and optional ports. |
| `dns_hostsfile` | Select the hosts file. Defaults to `/etc/hosts`. |
| `dns_valid_ttl` | Override the TTL returned by DNS, in seconds. |
| `dns_stale_ttl` | How long a stale answer can be reused, in seconds. Defaults to 3600. |
| `dns_not_found_ttl`, `dns_error_ttl` | Cache a missing record or an error for 30 seconds or 1 second respectively by default. |

These settings apply to the implemented `dns_*` resolver. The alternate `new_dns_client` and its `resolver_*` settings have no separate resolver implementation.

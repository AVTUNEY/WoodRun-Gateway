# prometheus

<img src="../../assets/plugin-icons/prometheus.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Observability](README.md#observability)

Expose gateway counters and histograms in Prometheus text format.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: prometheus
    config:
      status_code_metrics: true
      latency_metrics: true
```

After enabling the plugin and sending requests, fetch `curl -s localhost:8007/metrics` from the Status API. This example enables status-code counters and latency histograms. Connection gauges describe the gateway’s listeners. AI and Wasm metric collection are unavailable.

See [Readiness, metrics and request logs](../operations/monitoring.md) for the scrape endpoint, metric names and how to compare request and upstream latency.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `per_consumer` | boolean | `false` |
| `status_code_metrics` | boolean | `false` |
| `ai_metrics` | boolean | `false` |
| `latency_metrics` | boolean | `false` |
| `bandwidth_metrics` | boolean | `false` |
| `upstream_health_metrics` | boolean | `false` |
| `wasm_metrics` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/prometheus
```

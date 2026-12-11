# datadog

<img src="../../assets/plugin-icons/datadog.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Observability](README.md#observability)

Send gateway metrics to a DogStatsD receiver.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: datadog
    config:
      host: 127.0.0.1
      port: 8125
```

Set the address of the agent as seen from the gateway. After sending traffic, look for request counts and latency in the receiver. Adjust the `metrics` list and tag names to match the series you want to collect.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `host` | string | `"localhost"` |
| `port` | integer | `8125` |
| `prefix` | string | `"woodrun"` |
| `service_name_tag` | string | `"name"` |
| `status_tag` | string | `"status"` |
| `consumer_tag` | string | `"consumer"` |
| `retry_count` | integer | — |
| `queue_size` | integer | — |
| `flush_timeout` | number | — |
| `queue` | record | — |
| `queue.max_batch_size` | integer | `1` |
| `queue.max_coalescing_delay` | number | `1` |
| `queue.max_entries` | integer | `10000` |
| `queue.max_bytes` | integer | — |
| `queue.max_retry_time` | number | `60` |
| `queue.initial_retry_delay` | number | `0.01` |
| `queue.max_retry_delay` | number | `60` |
| `queue.concurrency_limit` | integer (`-1`, `1`) | `1` |
| `metrics` | array of records | See schema below |
| `metrics[].name` | string (`gateway_latency`, `latency`, `request_count`, `request_size`, `response_size`, `upstream_latency`) | — |
| `metrics[].stat_type` | string (`counter`, `gauge`, `histogram`, `meter`, `set`, `timer`, `distribution`) | — |
| `metrics[].tags` | array of strings | — |
| `metrics[].sample_rate` | number | — |
| `metrics[].consumer_identifier` | string (`consumer_id`, `custom_id`, `username`) | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/datadog
```

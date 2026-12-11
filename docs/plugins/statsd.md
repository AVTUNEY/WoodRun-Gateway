# statsd

<img src="../../assets/plugin-icons/statsd.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Observability](README.md#observability)

Publish request metrics to a StatsD receiver.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: statsd
    config:
      host: 127.0.0.1
      port: 8125
      prefix: gateway
```

Set the receiver’s address and send traffic through the route. Counters, latencies and other configured metrics use the selected prefix. Use this plugin for HTTP traffic. Stream metric batches currently fail to send. UDP is the default transport. Set `use_tcp` for a receiver that accepts StatsD over TCP.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `host` | string | `"localhost"` |
| `port` | integer | `8125` |
| `prefix` | string | `"woodrun"` |
| `metrics` | array of records | See schema below |
| `metrics[].name` | string | — |
| `metrics[].stat_type` | string (`counter`, `gauge`, `histogram`, `meter`, `set`, `timer`) | — |
| `metrics[].sample_rate` | number | — |
| `metrics[].consumer_identifier` | string (`consumer_id`, `custom_id`, `username`) | — |
| `metrics[].service_identifier` | string (`service_id`, `service_name`, `service_host`, `service_name_or_host`) | — |
| `metrics[].workspace_identifier` | string (`workspace_id`, `workspace_name`) | — |
| `allow_status_codes` | array of strings | — |
| `udp_packet_size` | number | `0` |
| `use_tcp` | boolean | `false` |
| `hostname_in_prefix` | boolean | `false` |
| `consumer_identifier_default` | string (`consumer_id`, `custom_id`, `username`) | `"custom_id"` |
| `service_identifier_default` | string (`service_id`, `service_name`, `service_host`, `service_name_or_host`) | `"service_name_or_host"` |
| `workspace_identifier_default` | string (`workspace_id`, `workspace_name`) | `"workspace_id"` |
| `retry_count` | integer | — |
| `queue_size` | integer | — |
| `flush_timeout` | number | — |
| `tag_style` | string (`dogstatsd`, `influxdb`, `librato`, `signalfx`) | — |
| `queue` | record | — |
| `queue.max_batch_size` | integer | `1` |
| `queue.max_coalescing_delay` | number | `1` |
| `queue.max_entries` | integer | `10000` |
| `queue.max_bytes` | integer | — |
| `queue.max_retry_time` | number | `60` |
| `queue.initial_retry_delay` | number | `0.01` |
| `queue.max_retry_delay` | number | `60` |
| `queue.concurrency_limit` | integer (`-1`, `1`) | `1` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/statsd
```

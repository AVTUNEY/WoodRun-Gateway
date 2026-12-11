# opentelemetry

<img src="../../assets/plugin-icons/opentelemetry.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Observability](README.md#observability)

Propagate trace context and expose the trace ID on a response.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: opentelemetry
    config:
      http_response_header_for_traceid: X-Trace-Id
      traces_endpoint: http://127.0.0.1:4318/v1/traces
```

Use `propagation` to choose which formats to extract and inject. Setting `traces_endpoint` enables trace handling. The example returns the trace ID in `X-Trace-Id`. Enable tracing on the node with `WOODRUN_TRACING_INSTRUMENTATIONS=all` and `WOODRUN_TRACING_SAMPLING_RATE=1` to sample every request in a local test. The plugin batches sampled spans and sends them to the configured OTLP HTTP collector. Log export through `logs_endpoint` is unavailable in this release.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `traces_endpoint` | string | — |
| `logs_endpoint` | string | — |
| `headers` | map | — |
| `resource_attributes` | map | — |
| `queue` | record | `{"max_batch_size":200}` |
| `queue.max_batch_size` | integer | `1` |
| `queue.max_coalescing_delay` | number | `1` |
| `queue.max_entries` | integer | `10000` |
| `queue.max_bytes` | integer | — |
| `queue.max_retry_time` | number | `60` |
| `queue.initial_retry_delay` | number | `0.01` |
| `queue.max_retry_delay` | number | `60` |
| `queue.concurrency_limit` | integer (`-1`, `1`) | `1` |
| `batch_span_count` | integer | — |
| `batch_flush_delay` | integer | — |
| `connect_timeout` | integer | `1000` |
| `send_timeout` | integer | `5000` |
| `read_timeout` | integer | `5000` |
| `http_response_header_for_traceid` | string | — |
| `header_type` | string | `"preserve"` |
| `sampling_rate` | number | — |
| `propagation` | record | `{"default_format":"w3c"}` |
| `propagation.extract` | array of strings (`jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |
| `propagation.clear` | array of strings | — |
| `propagation.inject` | array of strings (`preserve`, `b3-single`, `jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |
| `propagation.default_format` | string (`b3-single`, `jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/opentelemetry
```

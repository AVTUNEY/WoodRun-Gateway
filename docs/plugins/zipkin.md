# zipkin

<img src="../../assets/plugin-icons/zipkin.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Observability](README.md#observability)

Propagate trace context and report sampled spans to a Zipkin collector.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: zipkin
    config:
      http_endpoint: http://127.0.0.1:9411/api/v2/spans
      sample_ratio: 0.1
```

Set the collector’s v2 spans URL. The example samples a fraction of requests. Use `sample_ratio: 1` when checking a new collector with a small test workload. Trace propagation can also operate without a reporting endpoint.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `local_service_name` | string | `"woodrun"` |
| `http_endpoint` | string | — |
| `sample_ratio` | number | `0.001` |
| `default_service_name` | string | — |
| `include_credential` | boolean | `true` |
| `traceid_byte_count` | integer (`8`, `16`) | `16` |
| `header_type` | string | `"preserve"` |
| `default_header_type` | string (`b3`, `b3-single`, `w3c`, `jaeger`, `ot`, `aws`, `datadog`, `gcp`, `instana`) | `"b3"` |
| `tags_header` | string | `"Zipkin-Tags"` |
| `static_tags` | array of records | — |
| `static_tags[].name` | string | — |
| `static_tags[].value` | string | — |
| `http_span_name` | string (`method`, `method_path`) | `"method"` |
| `connect_timeout` | integer | `2000` |
| `send_timeout` | integer | `5000` |
| `read_timeout` | integer | `5000` |
| `http_response_header_for_traceid` | string | — |
| `phase_duration_flavor` | string (`annotations`, `tags`) | `"annotations"` |
| `queue` | record | — |
| `queue.max_batch_size` | integer | `1` |
| `queue.max_coalescing_delay` | number | `1` |
| `queue.max_entries` | integer | `10000` |
| `queue.max_bytes` | integer | — |
| `queue.max_retry_time` | number | `60` |
| `queue.initial_retry_delay` | number | `0.01` |
| `queue.max_retry_delay` | number | `60` |
| `queue.concurrency_limit` | integer (`-1`, `1`) | `1` |
| `propagation` | record | `{"default_format":"b3"}` |
| `propagation.extract` | array of strings (`jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |
| `propagation.clear` | array of strings | — |
| `propagation.inject` | array of strings (`preserve`, `b3-single`, `jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |
| `propagation.default_format` | string (`b3-single`, `jaeger`, `ot`, `datadog`, `aws`, `gcp`, `instana`, `w3c`, `b3`) | — |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/zipkin
```

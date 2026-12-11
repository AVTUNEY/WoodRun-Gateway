# aws-lambda

<img src="../../assets/plugin-icons/aws-lambda.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [Serverless](README.md#serverless)

Invoke an AWS Lambda function when a request matches the route.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: aws-lambda
    config:
      function_name: orders
      aws_region: us-east-1
      forward_request_body: true
```

Set the function name and its AWS region. The gateway needs credentials with permission to invoke that function. The example uses WoodRun’s AWS credential chain. Enable the relevant `forward_request_*` fields when the function needs parts of the original HTTP request.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `timeout` | number | `60000` |
| `keepalive` | number | `60000` |
| `aws_key` | string | — |
| `aws_secret` | string | — |
| `aws_assume_role_arn` | string | — |
| `aws_role_session_name` | string | `"woodrun"` |
| `aws_sts_endpoint_url` | string | — |
| `aws_region` | string | — |
| `function_name` | string | — |
| `qualifier` | string | — |
| `invocation_type` | string (`RequestResponse`, `Event`, `DryRun`) | `"RequestResponse"` |
| `log_type` | string (`Tail`, `None`) | `"Tail"` |
| `host` | string | — |
| `port` | integer | `443` |
| `disable_https` | boolean | `false` |
| `unhandled_status` | integer | — |
| `forward_request_method` | boolean | `false` |
| `forward_request_uri` | boolean | `false` |
| `forward_request_headers` | boolean | `false` |
| `forward_request_body` | boolean | `false` |
| `is_proxy_integration` | boolean | `false` |
| `awsgateway_compatible` | boolean | `false` |
| `proxy_url` | string | — |
| `skip_large_bodies` | boolean | `true` |
| `base64_encode_body` | boolean | `true` |
| `aws_imds_protocol_version` | string (`v1`, `v2`) | `"v1"` |
| `empty_arrays_mode` | string (`legacy`, `correct`) | `"legacy"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/aws-lambda
```

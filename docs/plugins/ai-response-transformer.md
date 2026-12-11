# ai-response-transformer

<img src="../../assets/plugin-icons/ai-response-transformer.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [AI gateway](README.md#ai-gateway)

Ask a model to transform a proxied response before returning it to the client.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ai-response-transformer
    config:
      prompt: Summarize the order status in one sentence.
      llm:
        route_type: llm/v1/chat
        auth:
          header_name: Authorization
          header_value: Bearer YOUR_PROVIDER_KEY
        model:
          provider: openai
          name: YOUR_MODEL_ID
```

Attach this to the route whose upstream produces the original body. Set the provider key and model ID to values for your account. The upstream response is input to the model, so choose a route whose data is appropriate to share with that provider.

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `prompt` | string | — |
| `transformation_extract_pattern` | string | — |
| `parse_llm_response_json_instructions` | boolean | `false` |
| `http_timeout` | integer | `60000` |
| `https_verify` | boolean | `true` |
| `max_request_body_size` | integer | `8192` |
| `http_proxy_host` | string | — |
| `http_proxy_port` | integer | — |
| `https_proxy_host` | string | — |
| `https_proxy_port` | integer | — |
| `llm` | record | — |
| `llm.route_type` | string (`llm/v1/chat`, `llm/v1/completions`, `preserve`) | — |
| `llm.auth` | record | — |
| `llm.auth.header_name` | string | — |
| `llm.auth.header_value` | string | — |
| `llm.auth.param_name` | string | — |
| `llm.auth.param_value` | string | — |
| `llm.auth.param_location` | string (`query`, `body`) | — |
| `llm.auth.azure_use_managed_identity` | boolean | `false` |
| `llm.auth.azure_client_id` | string | — |
| `llm.auth.azure_client_secret` | string | — |
| `llm.auth.azure_tenant_id` | string | — |
| `llm.auth.gcp_use_service_account` | boolean | `false` |
| `llm.auth.gcp_service_account_json` | string | — |
| `llm.auth.aws_access_key_id` | string | — |
| `llm.auth.aws_secret_access_key` | string | — |
| `llm.auth.allow_override` | boolean | `false` |
| `llm.model` | record | — |
| `llm.model.provider` | string (`openai`, `azure`, `anthropic`, `cohere`, `mistral`, `llama2`, `gemini`, `bedrock`, `huggingface`) | — |
| `llm.model.name` | string | — |
| `llm.model.options` | record | — |
| `llm.model.options.max_tokens` | integer | — |
| `llm.model.options.input_cost` | number | — |
| `llm.model.options.output_cost` | number | — |
| `llm.model.options.temperature` | number | — |
| `llm.model.options.top_p` | number | — |
| `llm.model.options.top_k` | integer | — |
| `llm.model.options.anthropic_version` | string | — |
| `llm.model.options.azure_instance` | string | — |
| `llm.model.options.azure_api_version` | string | `"2023-05-15"` |
| `llm.model.options.azure_deployment_id` | string | — |
| `llm.model.options.llama2_format` | string (`raw`, `openai`, `ollama`) | — |
| `llm.model.options.mistral_format` | string (`openai`, `ollama`) | — |
| `llm.model.options.upstream_url` | string | — |
| `llm.model.options.upstream_path` | string | — |
| `llm.model.options.gemini` | record | — |
| `llm.model.options.gemini.api_endpoint` | string | — |
| `llm.model.options.gemini.project_id` | string | — |
| `llm.model.options.gemini.location_id` | string | — |
| `llm.model.options.bedrock` | record | — |
| `llm.model.options.bedrock.aws_region` | string | — |
| `llm.model.options.huggingface` | record | — |
| `llm.model.options.huggingface.use_cache` | boolean | — |
| `llm.model.options.huggingface.wait_for_model` | boolean | — |
| `llm.logging` | record | — |
| `llm.logging.log_statistics` | boolean | `false` |
| `llm.logging.log_payloads` | boolean | `false` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ai-response-transformer
```

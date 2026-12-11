# ai-proxy

<img src="../../assets/plugin-icons/ai-proxy.png" width="24" height="24" alt=""> [Plugin catalog](README.md) › [AI gateway](README.md#ai-gateway)

Forward model requests to a configured provider.

## Example

Add this block under the service or route in your declarative file.

```yaml
plugins:
  - name: ai-proxy
    config:
      route_type: llm/v1/chat
      auth:
        header_name: Authorization
        header_value: Bearer YOUR_PROVIDER_KEY
      model:
        provider: openai
        name: YOUR_MODEL_ID
```

Choose a model your provider account can access and supply its credentials through your deployment’s secret configuration. For this chat route, send a JSON body such as `{"messages":[{"role":"user","content":"Hello"}]}` to the gateway route. The provider, route type and model options determine how WoodRun sends the request.

For a complete route you can run with a local fixture, including a streaming request, follow [Route AI requests](../ai-gateway.md).

## Configuration

| Field | Type and accepted values | Schema default |
|---|---|---|
| `route_type` | string (`llm/v1/chat`, `llm/v1/completions`, `preserve`) | — |
| `auth` | record | — |
| `auth.header_name` | string | — |
| `auth.header_value` | string | — |
| `auth.param_name` | string | — |
| `auth.param_value` | string | — |
| `auth.param_location` | string (`query`, `body`) | — |
| `auth.azure_use_managed_identity` | boolean | `false` |
| `auth.azure_client_id` | string | — |
| `auth.azure_client_secret` | string | — |
| `auth.azure_tenant_id` | string | — |
| `auth.gcp_use_service_account` | boolean | `false` |
| `auth.gcp_service_account_json` | string | — |
| `auth.aws_access_key_id` | string | — |
| `auth.aws_secret_access_key` | string | — |
| `auth.allow_override` | boolean | `false` |
| `model` | record | — |
| `model.provider` | string (`openai`, `azure`, `anthropic`, `cohere`, `mistral`, `llama2`, `gemini`, `bedrock`, `huggingface`) | — |
| `model.name` | string | — |
| `model.options` | record | — |
| `model.options.max_tokens` | integer | — |
| `model.options.input_cost` | number | — |
| `model.options.output_cost` | number | — |
| `model.options.temperature` | number | — |
| `model.options.top_p` | number | — |
| `model.options.top_k` | integer | — |
| `model.options.anthropic_version` | string | — |
| `model.options.azure_instance` | string | — |
| `model.options.azure_api_version` | string | `"2023-05-15"` |
| `model.options.azure_deployment_id` | string | — |
| `model.options.llama2_format` | string (`raw`, `openai`, `ollama`) | — |
| `model.options.mistral_format` | string (`openai`, `ollama`) | — |
| `model.options.upstream_url` | string | — |
| `model.options.upstream_path` | string | — |
| `model.options.gemini` | record | — |
| `model.options.gemini.api_endpoint` | string | — |
| `model.options.gemini.project_id` | string | — |
| `model.options.gemini.location_id` | string | — |
| `model.options.bedrock` | record | — |
| `model.options.bedrock.aws_region` | string | — |
| `model.options.huggingface` | record | — |
| `model.options.huggingface.use_cache` | boolean | — |
| `model.options.huggingface.wait_for_model` | boolean | — |
| `logging` | record | — |
| `logging.log_statistics` | boolean | `false` |
| `logging.log_payloads` | boolean | `false` |
| `response_streaming` | string (`allow`, `deny`, `always`) | `"allow"` |
| `max_request_body_size` | integer | `8192` |
| `model_name_header` | boolean | `true` |
| `llm_format` | string (`openai`, `bedrock`, `gemini`) | `"openai"` |

Read the full schema, including validation rules, on the gateway’s Admin API.

```sh
curl -s localhost:8001/schemas/plugins/ai-proxy
```

# Route AI requests

The [ai-proxy](plugins/ai-proxy.md) plugin connects a route to a model provider. You can exercise the client request, gateway routing and response format locally before choosing a provider or supplying credentials.

## Connect a provider

Set `config.model.provider` on the [AI Proxy plugin](plugins/ai-proxy.md). Use `model.name` for the upstream model and `auth` for its credentials. Choose the driver that matches your deployment.

| Provider | Driver ID | Connection settings |
|---|---|---|
| <a name="provider-openai"></a><img src="../assets/provider-icons/openai.webp" width="28" height="28" alt=""> **OpenAI** | `openai` | Set the model ID in `model.name` and send a bearer key with `auth.header_name` and `auth.header_value`. |
| <a name="provider-azure"></a><img src="../assets/provider-icons/azure.webp" width="28" height="28" alt=""> **Azure OpenAI** | `azure` | Set `azure_instance`, `azure_deployment_id`, and `azure_api_version` under `model.options`. Use an API key or Azure managed identity. |
| <a name="provider-anthropic"></a><img src="../assets/provider-icons/anthropic.webp" width="28" height="28" alt=""> **Anthropic** | `anthropic` | Set the model ID, send the key in `x-api-key`, and choose the API version with `model.options.anthropic_version`. |
| <a name="provider-cohere"></a><img src="../assets/provider-icons/cohere.webp" width="28" height="28" alt=""> **Cohere** | `cohere` | Set `model.name` to the Cohere model ID and pass the bearer key in the `Authorization` header. |
| <a name="provider-mistral"></a><img src="../assets/provider-icons/mistral.webp" width="28" height="28" alt=""> **Mistral** | `mistral` | Set `model.options.upstream_url` to your model endpoint and `mistral_format` to `openai` or `ollama`. |
| <a name="provider-llama2"></a><img src="../assets/provider-icons/meta.webp" width="28" height="28" alt=""> **Llama 2** | `llama2` | Set `model.options.upstream_url` to your model server and select `raw`, `openai`, or `ollama` with `llama2_format`. |
| <a name="provider-huggingface"></a><img src="../assets/provider-icons/huggingface.webp" width="28" height="28" alt=""> **Hugging Face** | `huggingface` | Set the model ID or override the base endpoint with `model.options.upstream_url`. Set cache and model-loading preferences under `model.options.huggingface`. |
| <a name="provider-gemini"></a><img src="../assets/provider-icons/gemini.webp" width="28" height="28" alt=""> **Google Gemini** | `gemini` | Use an API key, or configure a service account and the Vertex project and location under `model.options.gemini`. |
| <a name="provider-bedrock"></a><img src="../assets/provider-icons/bedrock.webp" width="28" height="28" alt=""> **Amazon Bedrock** | `bedrock` | Set the model ID, select the region with `model.options.bedrock.aws_region` or `AWS_REGION`, and configure AWS credentials for request signing. |

Check the [configuration reference](plugins/ai-proxy.md#configuration) for field names and defaults. The available operations depend on the driver. When moving from the fixture below to a provider, remove the fixture URL or replace it with your deployment endpoint.

## Try a chat request locally

From the WoodRun repository root, publish the included echo server and start it from the directory containing the recorded provider responses. Leave it running.

```sh
dotnet publish tests/WoodRun.EchoUpstream -c Release -o out/echo
echo_dll="$PWD/out/echo/WoodRun.EchoUpstream.dll"
(cd examples && dotnet "$echo_dll" 9010)
```

In a second terminal, save this as `woodrun.yml` and start a [local DB-less node](operations/node-settings.md#start-a-local-node). The example key is dummy data and the provider URL points to the local fixture.

```yaml
_format_version: "3.0"
services:
  - name: local-model
    url: http://127.0.0.1:9010
    routes:
      - name: chat
        paths: [/chat]
        plugins:
          - name: ai-proxy
            config:
              route_type: llm/v1/chat
              auth: {header_name: Authorization, header_value: "Bearer example"}
              model:
                provider: openai
                name: demo-model
                options:
                  upstream_url: http://127.0.0.1:9010/__llm/openai-llm-v1-chat-good/v1/chat/completions
```

```sh
curl -s http://127.0.0.1:8000/chat -H 'Content-Type: application/json' \
  -d '{"messages":[{"role":"user","content":"What is 1 + 1?"}]}'
```

Read the assistant message in `choices[0].message.content`. The fixture returns a recorded response for any prompt.

## Stream the response

Change the fixture name in `upstream_url` from `openai-llm-v1-chat-good` to `openai-llm-v1-chat-stream`. Reload the file with `curl -s localhost:8001/config -F config=@woodrun.yml`, then request a stream.

```sh
curl -N http://127.0.0.1:8000/chat \
  -H 'Content-Type: application/json' -H 'Accept: text/event-stream' \
  -d '{"messages":[{"role":"user","content":"Hello"}],"stream":true}'
```

The response contains server-sent events with incremental content followed by `data: [DONE]`.

## Shape prompts and application responses

On a chat route, use [ai-prompt-template](plugins/ai-prompt-template.md) to expand a named template, [ai-prompt-decorator](plugins/ai-prompt-decorator.md) to add messages, and [ai-prompt-guard](plugins/ai-prompt-guard.md) to filter the resulting prompt before ai-proxy sends it. Their priorities determine that sequence.

For an ordinary application upstream, [ai-request-transformer](plugins/ai-request-transformer.md) can ask a model to rewrite the incoming body, and [ai-response-transformer](plugins/ai-response-transformer.md) can transform the outgoing response. Each transformer has its own model and prompt configuration.

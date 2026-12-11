# Route AI requests

The [ai-proxy](plugins/ai-proxy.md) plugin connects a route to a model provider. You can exercise the client request, gateway routing and response format locally before choosing a provider or supplying credentials.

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

## Connect a provider

Replace the fixture model and key with values for your deployment. Remove the local `upstream_url` override for drivers that construct their own provider URL, or set it to your actual model endpoint. Set `route_type` to match the operation. The plugin schema lists chat, completions and preserve modes. Support for a given operation depends on the driver.

| Driver | Configuration to check |
|---|---|
| `openai`, `cohere` | Provider model ID and authorization header. |
| `anthropic` | Model ID, API key header and `model.options.anthropic_version`. |
| `azure` | Azure instance, deployment ID, API version, and API key or managed identity. |
| `mistral`, `llama2` | Model endpoint and the matching `mistral_format` or `llama2_format` for your model server. |
| `huggingface` | Model ID, endpoint and Hugging Face generation options. |
| `gemini` | API key, or the project, location and service account for Vertex. |
| `bedrock` | AWS region, model ID and credentials used to sign the request. |

See the [provider fields](plugins/ai-proxy.md#configuration) for the exact configuration names.

## Shape prompts and application responses

On a chat route, use [ai-prompt-template](plugins/ai-prompt-template.md) to expand a named template, [ai-prompt-decorator](plugins/ai-prompt-decorator.md) to add messages, and [ai-prompt-guard](plugins/ai-prompt-guard.md) to filter the resulting prompt before ai-proxy sends it. Their priorities determine that sequence.

For an ordinary application upstream, [ai-request-transformer](plugins/ai-request-transformer.md) can ask a model to rewrite the incoming body, and [ai-response-transformer](plugins/ai-response-transformer.md) can transform the outgoing response. Each transformer has its own model and prompt configuration.

# WoodRun

WoodRun is a self-hosted API gateway for .NET 10. Put it in front of your services to route HTTP, gRPC, TCP, TLS, and UDP traffic. Configure authentication, rate limits, request transformations, logs, metrics, and traces with plugins. It runs from a declarative configuration file or PostgreSQL.

[Quickstart](#send-your-first-request) · [Plugin catalog](docs/plugins/README.md) · [AI provider setup](docs/ai-gateway.md#connect-a-provider) · [Downloads](https://github.com/AVTUNEY/WoodRun-Gateway/releases)

## Plugins and integrations

All 43 plugins ship with the gateway. Pick one to open its configuration guide.

| Category | Plugins |
|---|---|
| [<img src="assets/plugin-icons/key-auth.png" width="28" height="28" alt=""> **Authentication**](docs/plugins/README.md#authentication) | [ACL](docs/plugins/acl.md) · [Basic Auth](docs/plugins/basic-auth.md) · [HMAC Auth](docs/plugins/hmac-auth.md) · [JWT](docs/plugins/jwt.md) · [Key Auth](docs/plugins/key-auth.md) · [LDAP Auth](docs/plugins/ldap-auth.md) · [OAuth 2.0](docs/plugins/oauth2.md) · [Session](docs/plugins/session.md) |
| [<img src="assets/plugin-icons/rate-limiting.png" width="28" height="28" alt=""> **Traffic control**](docs/plugins/README.md#traffic-control) | [ACME](docs/plugins/acme.md) · [Bot Detection](docs/plugins/bot-detection.md) · [CORS](docs/plugins/cors.md) · [IP Restriction](docs/plugins/ip-restriction.md) · [Proxy Cache](docs/plugins/proxy-cache.md) · [Rate Limiting](docs/plugins/rate-limiting.md) · [Redirect](docs/plugins/redirect.md) · [Request Size Limiting](docs/plugins/request-size-limiting.md) · [Request Termination](docs/plugins/request-termination.md) · [Response Rate Limiting](docs/plugins/response-ratelimiting.md) |
| [<img src="assets/plugin-icons/grpc-gateway.png" width="28" height="28" alt=""> **Transformations**](docs/plugins/README.md#transformations) | [Correlation ID](docs/plugins/correlation-id.md) · [gRPC Gateway](docs/plugins/grpc-gateway.md) · [gRPC-Web](docs/plugins/grpc-web.md) · [Request Transformer](docs/plugins/request-transformer.md) · [Response Transformer](docs/plugins/response-transformer.md) · [Standard Webhooks](docs/plugins/standard-webhooks.md) |
| [<img src="assets/plugin-icons/aws-lambda.png" width="28" height="28" alt=""> **Serverless**](docs/plugins/README.md#serverless) | [AWS Lambda](docs/plugins/aws-lambda.md) · [Azure Functions](docs/plugins/azure-functions.md) |
| [<img src="assets/plugin-icons/opentelemetry.png" width="28" height="28" alt=""> **Observability**](docs/plugins/README.md#observability) | [Datadog](docs/plugins/datadog.md) · [OpenTelemetry](docs/plugins/opentelemetry.md) · [Prometheus](docs/plugins/prometheus.md) · [StatsD](docs/plugins/statsd.md) · [Zipkin](docs/plugins/zipkin.md) |
| [<img src="assets/plugin-icons/http-log.png" width="28" height="28" alt=""> **Logging**](docs/plugins/README.md#logging) | [File Log](docs/plugins/file-log.md) · [HTTP Log](docs/plugins/http-log.md) · [Loggly](docs/plugins/loggly.md) · [Syslog](docs/plugins/syslog.md) · [TCP Log](docs/plugins/tcp-log.md) · [UDP Log](docs/plugins/udp-log.md) |
| [<img src="assets/plugin-icons/ai-proxy.png" width="28" height="28" alt=""> **AI gateway**](docs/plugins/README.md#ai-gateway) | [AI Prompt Decorator](docs/plugins/ai-prompt-decorator.md) · [AI Prompt Guard](docs/plugins/ai-prompt-guard.md) · [AI Prompt Template](docs/plugins/ai-prompt-template.md) · [AI Proxy](docs/plugins/ai-proxy.md) · [AI Request Transformer](docs/plugins/ai-request-transformer.md) · [AI Response Transformer](docs/plugins/ai-response-transformer.md) |

**AI model providers**

[<img src="assets/provider-icons/openai.webp" width="22" height="22" alt=""> OpenAI](docs/ai-gateway.md#provider-openai) · [<img src="assets/provider-icons/azure.webp" width="22" height="22" alt=""> Azure OpenAI](docs/ai-gateway.md#provider-azure) · [<img src="assets/provider-icons/anthropic.webp" width="22" height="22" alt=""> Anthropic](docs/ai-gateway.md#provider-anthropic) · [<img src="assets/provider-icons/cohere.webp" width="22" height="22" alt=""> Cohere](docs/ai-gateway.md#provider-cohere) · [<img src="assets/provider-icons/mistral.webp" width="22" height="22" alt=""> Mistral](docs/ai-gateway.md#provider-mistral) · [<img src="assets/provider-icons/meta.webp" width="22" height="22" alt=""> Llama 2](docs/ai-gateway.md#provider-llama2) · [<img src="assets/provider-icons/huggingface.webp" width="22" height="22" alt=""> Hugging Face](docs/ai-gateway.md#provider-huggingface) · [<img src="assets/provider-icons/gemini.webp" width="22" height="22" alt=""> Google Gemini](docs/ai-gateway.md#provider-gemini) · [<img src="assets/provider-icons/bedrock.webp" width="22" height="22" alt=""> Amazon Bedrock](docs/ai-gateway.md#provider-bedrock)

## Send your first request

Use a terminal with the .NET 10 SDK, curl, and Git on macOS or Linux. The example runs entirely on loopback. The sample ASP.NET Core app serves `/hello.txt` on port 18081 and WoodRun accepts traffic on port 18080.

```sh
git clone https://github.com/AVTUNEY/WoodRun-Gateway.git
cd WoodRun-Gateway
dotnet run --file examples/quickstart/upstream/Upstream.cs
```

In a second terminal, change to the repository root and start WoodRun.

```sh
WOODRUN_DATABASE=off \
WOODRUN_PREFIX="$(mktemp -d)" \
WOODRUN_DECLARATIVE_CONFIG="$PWD/examples/quickstart/gateway.yml" \
WOODRUN_PROXY_LISTEN=127.0.0.1:18080 \
WOODRUN_ADMIN_LISTEN=off \
WOODRUN_STATUS_LISTEN=off \
dotnet run --project src/WoodRun.Host -c Release -- start
```

After `WoodRun started` appears, send a request from a third terminal.

```sh
curl -isS --fail http://127.0.0.1:18080/hello.txt
```

The response includes `HTTP/1.1 200 OK`, a `Via` header containing `woodrun/0.1.0`, and this body.

```text
Hello from behind WoodRun.
```

Press Ctrl-C in the gateway and upstream terminals to stop them. Edit [gateway.yml](examples/quickstart/gateway.yml) to point the service at your own upstream and restart the gateway.

## Run a release

The release archives contain the host, plugins, licenses, and third-party notices. Install the ASP.NET Core 10 runtime for your platform, verify the archive against `SHA256SUMS`, and extract it. Run `./woodrun version` in the extracted directory. To use the example above with the release binary, set the same environment variables and replace the gateway's `dotnet run` command with the absolute path to `woodrun` followed by `start`. [Releases](https://github.com/AVTUNEY/WoodRun-Gateway/releases)

## Documentation

Start with the [documentation overview](docs/README.md) or [run an authenticated route](docs/getting-started.md).

- [Configuration](docs/configuration.md), [routing](docs/routing.md), and the [Admin API](docs/admin-api.md)
- [Plugin configuration and examples](docs/plugins/README.md)
- [PostgreSQL setup](docs/operations/postgres.md), [hybrid deployment](docs/operations/hybrid-mode.md), and [monitoring](docs/operations/monitoring.md)
- [Benchmarks and soak results](docs/benchmarks.md) and [known limitations](docs/limitations.md)

See [CONTRIBUTING.md](CONTRIBUTING.md) for local checks and [SECURITY.md](SECURITY.md) for private reporting.

## License

WoodRun is distributed under Apache 2.0. Attribution and redistributed dependency terms travel with the release. [License](LICENSE) · [Notice](NOTICE) · [Third-party licenses](licenses/)

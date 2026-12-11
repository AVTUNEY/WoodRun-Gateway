# Plugin catalog

WoodRun bundles 43 plugins. Use the plugin ID in your declarative configuration. Select a plugin for a YAML example, its configuration fields, and their defaults.

[Authentication](#authentication) · [Traffic control](#traffic-control) · [Transformations](#transformations) · [Logging](#logging) · [Observability](#observability) · [Serverless](#serverless) · [AI gateway](#ai-gateway)

For model backends, see the [nine AI provider drivers](../ai-gateway.md#connect-a-provider). For execution order, see [plugin scope and priority](../plugin-scopes.md).

## Authentication

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/acl.png" width="28" height="28" alt=""> `acl`](acl.md) | Restrict a route to authenticated consumers in selected groups. | 950 |
| [<img src="../../assets/plugin-icons/basic-auth.png" width="28" height="28" alt=""> `basic-auth`](basic-auth.md) | Authenticate a consumer with an HTTP Basic username and password. | 1100 |
| [<img src="../../assets/plugin-icons/hmac-auth.png" width="28" height="28" alt=""> `hmac-auth`](hmac-auth.md) | Verify requests signed with a consumer’s HMAC credential. | 1030 |
| [<img src="../../assets/plugin-icons/jwt.png" width="28" height="28" alt=""> `jwt`](jwt.md) | Verify signed JSON Web Tokens using credentials attached to consumers. | 1450 |
| [<img src="../../assets/plugin-icons/key-auth.png" width="28" height="28" alt=""> `key-auth`](key-auth.md) | Identify a consumer from an API key in a header, query parameter, or request body. | 1250 |
| [<img src="../../assets/plugin-icons/ldap-auth.png" width="28" height="28" alt=""> `ldap-auth`](ldap-auth.md) | Verify client credentials by binding to an LDAP directory. | 1200 |
| [<img src="../../assets/plugin-icons/oauth2.png" width="28" height="28" alt=""> `oauth2`](oauth2.md) | Issue OAuth 2.0 access tokens and validate bearer requests on a PostgreSQL-backed gateway. | 1400 |
| [<img src="../../assets/plugin-icons/session.png" width="28" height="28" alt=""> `session`](session.md) | Reuse an authenticated consumer identity through a session cookie. | 1900 |

## Traffic control

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/acme.png" width="28" height="28" alt=""> `acme`](acme.md) | Issue and renew TLS certificates with an ACME HTTP-01 challenge. | 1705 |
| [<img src="../../assets/plugin-icons/bot-detection.png" width="28" height="28" alt=""> `bot-detection`](bot-detection.md) | Filter requests by matching the User-Agent header against bot patterns. | 2500 |
| [<img src="../../assets/plugin-icons/cors.png" width="28" height="28" alt=""> `cors`](cors.md) | Answer browser preflight requests and set cross-origin response headers. | 2000 |
| [<img src="../../assets/plugin-icons/ip-restriction.png" width="28" height="28" alt=""> `ip-restriction`](ip-restriction.md) | Allow or deny client IP addresses and CIDR ranges. | 990 |
| [<img src="../../assets/plugin-icons/proxy-cache.png" width="28" height="28" alt=""> `proxy-cache`](proxy-cache.md) | Cache eligible upstream responses in node memory. | 100 |
| [<img src="../../assets/plugin-icons/rate-limiting.png" width="28" height="28" alt=""> `rate-limiting`](rate-limiting.md) | Cap requests per time window using local, PostgreSQL, or Redis counters. | 910 |
| [<img src="../../assets/plugin-icons/redirect.png" width="28" height="28" alt=""> `redirect`](redirect.md) | Return a redirect when a route matches. | 779 |
| [<img src="../../assets/plugin-icons/request-size-limiting.png" width="28" height="28" alt=""> `request-size-limiting`](request-size-limiting.md) | Reject request bodies over a configured size. | 951 |
| [<img src="../../assets/plugin-icons/request-termination.png" width="28" height="28" alt=""> `request-termination`](request-termination.md) | Answer a matched request directly from the gateway. | 2 |
| [<img src="../../assets/plugin-icons/response-ratelimiting.png" width="28" height="28" alt=""> `response-ratelimiting`](response-ratelimiting.md) | Enforce usage limits from counters reported by the upstream. | 900 |

## Transformations

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/correlation-id.png" width="28" height="28" alt=""> `correlation-id`](correlation-id.md) | Forward a request identifier so the client and upstream can correlate their logs. | 100001 |
| [<img src="../../assets/plugin-icons/grpc-gateway.png" width="28" height="28" alt=""> `grpc-gateway`](grpc-gateway.md) | Transcode HTTP requests into gRPC calls using mappings from a protocol definition. | 998 |
| [<img src="../../assets/plugin-icons/grpc-web.png" width="28" height="28" alt=""> `grpc-web`](grpc-web.md) | Translate browser gRPC-Web calls for a gRPC upstream. | 3 |
| [<img src="../../assets/plugin-icons/request-transformer.png" width="28" height="28" alt=""> `request-transformer`](request-transformer.md) | Change the request that WoodRun forwards to an upstream service. | 801 |
| [<img src="../../assets/plugin-icons/response-transformer.png" width="28" height="28" alt=""> `response-transformer`](response-transformer.md) | Change response headers or JSON fields before sending the response to the client. | 800 |
| [<img src="../../assets/plugin-icons/standard-webhooks.png" width="28" height="28" alt=""> `standard-webhooks`](standard-webhooks.md) | Verify the signature and timestamp of an incoming webhook. | 760 |

## Logging

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/file-log.png" width="28" height="28" alt=""> `file-log`](file-log.md) | Append serialized request records to a file on the gateway node. | 9 |
| [<img src="../../assets/plugin-icons/http-log.png" width="28" height="28" alt=""> `http-log`](http-log.md) | Send serialized gateway log entries to an HTTP collector. | 12 |
| [<img src="../../assets/plugin-icons/loggly.png" width="28" height="28" alt=""> `loggly`](loggly.md) | Send request logs to a Loggly syslog input. | 6 |
| [<img src="../../assets/plugin-icons/syslog.png" width="28" height="28" alt=""> `syslog`](syslog.md) | Write HTTP request logs to the node’s syslog service. | 4 |
| [<img src="../../assets/plugin-icons/tcp-log.png" width="28" height="28" alt=""> `tcp-log`](tcp-log.md) | Send serialized log entries to a TCP listener. | 7 |
| [<img src="../../assets/plugin-icons/udp-log.png" width="28" height="28" alt=""> `udp-log`](udp-log.md) | Send serialized log entries as UDP datagrams. | 8 |

## Observability

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/datadog.png" width="28" height="28" alt=""> `datadog`](datadog.md) | Send gateway metrics to a DogStatsD receiver. | 10 |
| [<img src="../../assets/plugin-icons/opentelemetry.png" width="28" height="28" alt=""> `opentelemetry`](opentelemetry.md) | Propagate trace context and export sampled spans to an OTLP HTTP collector. | 14 |
| [<img src="../../assets/plugin-icons/prometheus.png" width="28" height="28" alt=""> `prometheus`](prometheus.md) | Expose gateway counters and histograms in Prometheus text format. | 13 |
| [<img src="../../assets/plugin-icons/statsd.png" width="28" height="28" alt=""> `statsd`](statsd.md) | Publish request metrics to a StatsD receiver. | 11 |
| [<img src="../../assets/plugin-icons/zipkin.png" width="28" height="28" alt=""> `zipkin`](zipkin.md) | Propagate trace context and report sampled spans to a Zipkin collector. | 100000 |

## Serverless

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/aws-lambda.png" width="28" height="28" alt=""> `aws-lambda`](aws-lambda.md) | Invoke an AWS Lambda function when a request matches the route. | 750 |
| [<img src="../../assets/plugin-icons/azure-functions.png" width="28" height="28" alt=""> `azure-functions`](azure-functions.md) | Forward requests to an HTTP-triggered Azure Function. | 749 |

## AI gateway

| Plugin | What it does | Priority |
|---|---|---:|
| [<img src="../../assets/plugin-icons/ai-prompt-decorator.png" width="28" height="28" alt=""> `ai-prompt-decorator`](ai-prompt-decorator.md) | Add messages before or after a client’s chat messages. | 772 |
| [<img src="../../assets/plugin-icons/ai-prompt-guard.png" width="28" height="28" alt=""> `ai-prompt-guard`](ai-prompt-guard.md) | Filter chat prompts before they reach the model. | 771 |
| [<img src="../../assets/plugin-icons/ai-prompt-template.png" width="28" height="28" alt=""> `ai-prompt-template`](ai-prompt-template.md) | Expand a named template using properties supplied by the client. | 773 |
| [<img src="../../assets/plugin-icons/ai-proxy.png" width="28" height="28" alt=""> `ai-proxy`](ai-proxy.md) | Forward model requests to a configured provider. | 770 |
| [<img src="../../assets/plugin-icons/ai-request-transformer.png" width="28" height="28" alt=""> `ai-request-transformer`](ai-request-transformer.md) | Ask a model to rewrite the request body before the upstream receives it. | 777 |
| [<img src="../../assets/plugin-icons/ai-response-transformer.png" width="28" height="28" alt=""> `ai-response-transformer`](ai-response-transformer.md) | Ask a model to transform a proxied response before returning it to the client. | 768 |

## Unavailable plugins

The gateway does not execute Lua functions. [pre-function](pre-function.md) · [post-function](post-function.md)

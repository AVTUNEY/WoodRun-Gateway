# Plugin reference

Select a plugin for its configuration fields, defaults, and a request example. The gateway runs higher-priority plugins first within a phase. [Plugin scope and execution order](../plugin-scopes.md)

## Authentication

| Plugin | Priority |
|---|---:|
| [acl](acl.md) | 950 |
| [basic-auth](basic-auth.md) | 1100 |
| [hmac-auth](hmac-auth.md) | 1030 |
| [jwt](jwt.md) | 1450 |
| [key-auth](key-auth.md) | 1250 |
| [ldap-auth](ldap-auth.md) | 1200 |
| [oauth2](oauth2.md) | 1400 |
| [session](session.md) | 1900 |

## Traffic control

| Plugin | Priority |
|---|---:|
| [acme](acme.md) | 1705 |
| [bot-detection](bot-detection.md) | 2500 |
| [cors](cors.md) | 2000 |
| [ip-restriction](ip-restriction.md) | 990 |
| [proxy-cache](proxy-cache.md) | 100 |
| [rate-limiting](rate-limiting.md) | 910 |
| [redirect](redirect.md) | 779 |
| [request-size-limiting](request-size-limiting.md) | 951 |
| [request-termination](request-termination.md) | 2 |
| [response-ratelimiting](response-ratelimiting.md) | 900 |

## Transformations

| Plugin | Priority |
|---|---:|
| [correlation-id](correlation-id.md) | 100001 |
| [grpc-gateway](grpc-gateway.md) | 998 |
| [grpc-web](grpc-web.md) | 3 |
| [request-transformer](request-transformer.md) | 801 |
| [response-transformer](response-transformer.md) | 800 |
| [standard-webhooks](standard-webhooks.md) | 760 |

## Logging

| Plugin | Priority |
|---|---:|
| [file-log](file-log.md) | 9 |
| [http-log](http-log.md) | 12 |
| [loggly](loggly.md) | 6 |
| [syslog](syslog.md) | 4 |
| [tcp-log](tcp-log.md) | 7 |
| [udp-log](udp-log.md) | 8 |

## Observability

| Plugin | Priority |
|---|---:|
| [datadog](datadog.md) | 10 |
| [opentelemetry](opentelemetry.md) | 14 |
| [prometheus](prometheus.md) | 13 |
| [statsd](statsd.md) | 11 |
| [zipkin](zipkin.md) | 100000 |

## Serverless

| Plugin | Priority |
|---|---:|
| [aws-lambda](aws-lambda.md) | 750 |
| [azure-functions](azure-functions.md) | 749 |

## AI gateway

| Plugin | Priority |
|---|---:|
| [ai-prompt-decorator](ai-prompt-decorator.md) | 772 |
| [ai-prompt-guard](ai-prompt-guard.md) | 771 |
| [ai-prompt-template](ai-prompt-template.md) | 773 |
| [ai-proxy](ai-proxy.md) | 770 |
| [ai-request-transformer](ai-request-transformer.md) | 777 |
| [ai-response-transformer](ai-response-transformer.md) | 768 |

## Unavailable plugins

The gateway does not execute Lua functions. [pre-function](pre-function.md) · [post-function](post-function.md)

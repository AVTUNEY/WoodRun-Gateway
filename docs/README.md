# WoodRun documentation

WoodRun is a self-hosted .NET 10 API gateway. A route matches an incoming request to a service. Plugins can check credentials, limit traffic, and log the response.

[Quickstart](getting-started.md) · [43 plugins by category](plugins/README.md) · [9 AI providers](ai-gateway.md#connect-a-provider)

## Send your first request

[Install and run the gateway](getting-started.md) with a local upstream and an API key. Once both are running, send a request through the proxy.

```sh
example_key=alice-secret
curl -i localhost:8000/orders/42 -H "apikey: $example_key"
```

A successful request returns `200 OK`. The echo service sees `/42` because the gateway strips the route prefix `/orders`.

## Guides

- [**Configure a gateway** Define services and routes in YAML, validate changes, and reload a running node.](configuration.md)
- [**Route requests** Match paths, hosts, methods, or expressions to an upstream.](routing.md)
- [**Choose a plugin** Find authentication, traffic control, and observability plugins.](plugins/README.md)
- [**Monitor a deployment** Check readiness, collect metrics, and trace a request.](operations/monitoring.md)

## Find a feature

| Task | Guide |
|---|---|
| Choose ports, storage mode and CLI commands | [Node settings and CLI](operations/node-settings.md) |
| Configure services, routes, consumers, credentials and keys | [Declarative entities](configuration.md#entities) and [Admin API](admin-api.md#entities) |
| Match HTTP requests by path, host, method or expression | [Routes and matching](routing.md) |
| Balance targets, retry failures and configure DNS | [Load balancing and health checks](upstreams.md) |
| Serve HTTPS, select certificates, use upstream mTLS, or proxy gRPC and WebSocket | [TLS and HTTP protocols](proxy-protocols.md) |
| Route TCP, terminate or pass through TLS, and relay UDP | [Stream routes](stream.md) |
| Authenticate consumers, transform requests, cache responses, or invoke serverless functions | [Bundled plugin catalog](plugins/README.md) and [plugin scope](plugin-scopes.md) |
| Route model requests, shape prompts and stream responses | [AI provider setup](ai-gateway.md#connect-a-provider) and [prompt plugins](plugins/README.md#ai-gateway) |
| Supply secrets, store configuration in Postgres or distribute it to data planes | [Secret references](operations/vaults.md), [Postgres](operations/postgres.md) and [hybrid mode](operations/hybrid-mode.md) |
| Check readiness, collect metrics and follow a request | [Monitoring](operations/monitoring.md) |
| Evaluate a workload | [Known limitations](limitations.md) and [benchmarks](benchmarks.md) |


WoodRun is distributed under [Apache 2.0](https://github.com/AVTUNEY/WoodRun-Gateway/blob/main/LICENSE). [Attribution and notices](https://github.com/AVTUNEY/WoodRun-Gateway/blob/main/NOTICE)

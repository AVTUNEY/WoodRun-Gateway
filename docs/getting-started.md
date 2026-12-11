# Install and run

This guide runs WoodRun in DB-less mode: all configuration comes from one YAML file, and no database is needed.

## Install

The [release downloads](https://github.com/AVTUNEY/WoodRun-Gateway/releases/tag/v0.1.0) include Linux x64, Linux ARM64, and macOS ARM64 binaries for the ASP.NET Core 10 runtime. This walkthrough uses the .NET 10 SDK to build the gateway and its example upstream. Run the rest of this guide from the cloned repository.

```sh
git clone https://github.com/AVTUNEY/WoodRun-Gateway.git
cd WoodRun-Gateway
dotnet publish src/WoodRun.Host -c Release -o out
dotnet out/woodrun.dll version
```

## Write a config file

Save this as `woodrun.yml`. It proxies `/orders` to a service on port 9000, requires an API key, and allows five
requests per minute per consumer.

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    routes:
      - name: orders
        paths: [/orders]
    plugins:
      - name: key-auth
      - name: rate-limiting
        config: {minute: 5, policy: local}
consumers:
  - username: alice
    keyauth_credentials:
      - key: alice-secret
```

Check the file before you start the gateway:

```sh
dotnet out/woodrun.dll config parse woodrun.yml
```

```txt
parse successful
```

## Start the example upstream

From the WoodRun repository root, start the included echo service. Leave it running in this terminal.

```sh
dotnet run --project tests/WoodRun.EchoUpstream -c Release -- 9000
```

## Start the gateway

Open a second terminal in the WoodRun repository root.

Set node options with a [node settings file](operations/node-settings.md) or with `WOODRUN_*` environment variables. The prefix is the directory where
WoodRun keeps its runtime files; the default, `/usr/local/woodrun/`, usually needs root, so point it somewhere
writable.

```sh
WOODRUN_PREFIX=./prefix \
WOODRUN_DATABASE=off \
WOODRUN_DECLARATIVE_CONFIG=woodrun.yml \
dotnet out/woodrun.dll start
```

The proxy listens on port 8000 and the Admin API on `127.0.0.1:8001`.

## Send requests

Run the following commands in a third terminal. Without a key, the request stops at the gateway.

```sh
curl -i localhost:8000/orders
```

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/json; charset=utf-8
Server: woodrun/0.1.0
WWW-Authenticate: Key

{
  "message":"No API key found in request",
  "request_id":"55aa9b70adbbfcf2c5d42770f35c174e"
}
```

With a key, it reaches the upstream, and the rate-limiting headers show the remaining budget:

```sh
example_key=alice-secret
curl -i localhost:8000/orders/42 -H "apikey: $example_key"
```

```http
HTTP/1.1 200 OK
Via: 1.1 woodrun/0.1.0
X-RateLimit-Limit-Minute: 5
X-RateLimit-Remaining-Minute: 4
X-WoodRun-Upstream-Latency: 11
X-WoodRun-Proxy-Latency: 8
```

The echo service reports `"method":"GET"` and `"target":"/42"` in the body. The route strips the matched `/orders` prefix.

Repeat the authenticated request five more times within the same minute. The sixth authenticated request gets `429 Too Many Requests` with a `Retry-After` header.

## Inspect the gateway

```sh
curl -s localhost:8001/services
curl -s localhost:8001/status
```

To load a new config without a restart, post it to the Admin API:

```sh
curl -i localhost:8001/config -F config=@woodrun.yml
```

## Next

- [key-auth](plugins/key-auth.md), [rate-limiting](plugins/rate-limiting.md) and [cors](plugins/cors.md)
  reference pages.
- [Benchmarks](benchmarks.md): how throughput and latency are measured.

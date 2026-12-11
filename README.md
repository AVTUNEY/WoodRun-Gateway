# WoodRun

WoodRun is a self-hosted API gateway for .NET 10. Put it in front of your services to route HTTP, gRPC, TCP, TLS, and UDP traffic. Configure authentication, rate limits, request transformations, logs, metrics, and traces with plugins. It runs from a declarative configuration file or PostgreSQL.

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

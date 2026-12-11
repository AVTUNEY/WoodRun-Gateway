# Plugin scope and execution order

The node’s `plugins` setting loads plugin types. A `plugins` entry in your declarative file creates an instance with its own scope and configuration. To see the types loaded on a node, request `GET /plugins/enabled`. To see the configured instances, request `GET /plugins`.

## Override a service default on one route

This example attaches [correlation-id](plugins/correlation-id.md) to a service and defines a second instance on its priority route. Start the [echo upstream](getting-started.md#start-the-example-upstream) on port 9000.

```yaml
_format_version: "3.0"
services:
  - name: orders
    url: http://127.0.0.1:9000
    plugins:
      - name: correlation-id
        config: {header_name: X-Service-Id, echo_downstream: true}
    routes:
      - name: standard
        paths: [/standard]
      - name: priority
        paths: [/priority]
        plugins:
          - name: correlation-id
            config: {header_name: X-Route-Id, echo_downstream: true}
```

```sh
curl -i http://127.0.0.1:8000/standard
curl -i http://127.0.0.1:8000/priority
```

The first response includes `X-Service-Id`. The second includes `X-Route-Id`. WoodRun selects one matching configuration for this plugin type.

## Select a scope

A top-level plugin instance without entity references is global. Nest an instance under a service, route or consumer to apply it there. You can also specify references together on a top-level instance. Check the plugin schema for restrictions. For example, [ACME](plugins/acme.md) requires global scope.

For the same plugin type, WoodRun checks matching scopes in this order and uses the first match.

1. Route, service and consumer together
2. Route and consumer
3. Service and consumer
4. Route and service
5. Consumer
6. Route
7. Service
8. Global

Consumer-specific selection requires a known consumer. Pair a consumer policy with an authentication plugin such as [key-auth](plugins/key-auth.md) that establishes the consumer earlier in the request.

## Order different plugins

Different plugin types run according to their built-in priorities within the phases they implement. Higher priority runs first. The [plugin status table](plugins/README.md) lists the values. For example, key-auth identifies the caller before [ACL](plugins/acl.md) checks group membership. Changing the order of the YAML entries does not reorder those actions.

HTTP plugins can inspect or change requests before proxying, filter response headers or bodies, or record the completed request. Stream-capable plugins can act during preread or log a completed session. Set the instance’s `protocols` for [stream routes](stream.md).

## Implement a compiled plugin

In a source build, `WoodRun.Pdk.Plugins.IPluginDefinition` supplies a name, priority, configuration schema, any credential entity schemas, and a factory for the handler. Implement the phase interfaces your handler uses, such as `IAccessPhase` or `IHeaderFilterPhase`. The built-in correlation ID plugin in `src/WoodRun.Plugins.Transform/CorrelationId/` is a small example.

Register the definition in `src/WoodRun.Host/Hosting/BundledPlugins.cs`. To enable it with the default `plugins = bundled` setting, also add its name to `KnownNames.BundledPlugins` in `src/WoodRun.Configuration/Properties/KnownNames.cs`. Rebuild the host. Check `GET /plugins/enabled` and `GET /schemas/plugins/{name}` on the rebuilt node before attaching an instance. WoodRun loads its compiled catalog at startup. Lua functions and external plugin servers are listed under [Known limitations](limitations.md#not-available).

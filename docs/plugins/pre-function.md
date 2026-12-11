# pre-function

**Unsupported in WoodRun.** Existing configurations use `pre-function` to execute Lua before other plugins. WoodRun has no embedded Lua runtime, so a declarative file containing this plugin fails validation.

## Migrating a configuration

For request headers, query parameters or body fields, use [request-transformer](request-transformer.md). To answer a request at the gateway, use [request-termination](request-termination.md). For logic outside the bundled plugins, move the behavior into your application before removing the Lua configuration.

Check the revised file before loading it.

```sh
dotnet out/woodrun.dll config parse woodrun.yml
```

See [Known limitations](../limitations.md) for the other Lua-dependent features.

# post-function

**Unsupported in WoodRun.** Existing configurations use `post-function` to execute Lua after other plugins. WoodRun has no embedded Lua runtime, so a declarative file containing this plugin fails validation.

## Migrating a configuration

For response headers or JSON fields, use [response-transformer](response-transformer.md). To send a request record to a collector, use [http-log](http-log.md). For logic outside the bundled plugins, move the behavior into your application before removing the Lua configuration.

Check the revised file before loading it.

```sh
dotnet out/woodrun.dll config parse woodrun.yml
```

See [Known limitations](../limitations.md) for the other Lua-dependent features.

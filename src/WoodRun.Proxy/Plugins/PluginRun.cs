using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Proxy.Plugins;

internal sealed class PluginRun(PluginContext context, PluginChains chains, ILogger logger, TimeProvider time, Timing.RequestTiming? timing)
{
    private const string UnexpectedError = "An unexpected error occurred";

    private PhaseLists _downstream = chains.Globals;

    public PluginContext Context { get; } = context;

    public bool HasBodyFilters => _downstream.BodyFilter.Length > 0;

    public bool HasStreamingBodyFilters => _downstream.HasStreamingBodyFilter;

    public bool HasLog => _downstream.Log.Length > 0;

    public bool HasLogPlugins => chains.HasLogPlugins;

    public bool HasRewritePlugins => chains.Globals.Rewrite.Length > 0;

    public void BeginRewrite()
    {
        Context.Phase = PluginPhase.Rewrite;
        Context.Log.Phases.StartRewrite(Now());
    }

    public void EndRewrite() => Context.Log.Phases.EndRewrite(Now());

    public async ValueTask RewriteAsync()
    {
        BeginRewrite();
        await RunRewriteAsync();
        EndRewrite();
    }

    public void StartAccess() => Context.Log.Phases.StartAccess(Now());

    public void EndAccess() => Context.Log.Phases.EndAccess(Now());

    public void EndBodyFilter() => Context.Log.Phases.EndBodyFilter(Now());

    private async ValueTask RunRewriteAsync()
    {
        using var group = timing?.PluginGroup(chains.Globals.Rewrite.Length);
        foreach (var step in chains.Globals.Rewrite)
        {
            using var span = Context.Spans?.Plugin("rewrite", step.Name);
            using var measurement = timing?.Plugin(step.Name, step.Id);
            try
            {
                await step.Handler.RewriteAsync(Context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                Fail(step.Name, "rewrite", exception);
            }

            if (Context.Exit is not null)
            {
                return;
            }
        }
    }

    public async ValueTask AccessAsync(RoutePlugins plugins)
    {
        Context.Phase = PluginPhase.Access;
        if (!plugins.DependsOnConsumer)
        {
            _downstream = plugins.Collected;
            foreach (var entry in plugins.Entries)
            {
                await RunAccessAsync(entry.Name, entry.Default);
            }

            return;
        }

        var collected = new PhaseListsBuilder();
        foreach (var entry in plugins.Entries)
        {
            var handler = entry.Resolve(Context.Consumer?.Id);
            if (handler is not null)
            {
                collected.Add(entry.Name, handler.Handler, handler.Id, includeRewrite: false);
                await RunAccessAsync(entry.Name, handler);
            }
        }

        _downstream = collected.Build();
    }

    public void HeaderFilter()
    {
        Context.Phase = PluginPhase.HeaderFilter;
        Context.Log.Phases.StartHeaderFilter(Now());
        RunHeaderFilter();
        Context.Log.Phases.EndHeaderFilter(Now());
    }

    private void RunHeaderFilter()
    {
        using var group = timing?.PluginGroup(_downstream.HeaderFilter.Length);
        foreach (var step in _downstream.HeaderFilter)
        {
            using var span = Context.Spans?.Plugin("header_filter", step.Name);
            using var measurement = timing?.Plugin(step.Name, step.Id);
            try
            {
                step.Handler.HeaderFilter(Context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                PluginLog.PhaseFailed(logger, step.Name, "header_filter", exception);
            }

            if (Context.HeaderFilterExited)
            {
                return;
            }
        }
    }

    public ReadOnlyMemory<byte> FilterBody(ReadOnlyMemory<byte> body)
    {
        using var phase = timing?.Measure("body_filter");
        Context.Phase = PluginPhase.BodyFilter;
        using var group = timing?.PluginGroup(_downstream.BodyFilter.Length);
        foreach (var step in _downstream.BodyFilter)
        {
            using var measurement = timing?.Plugin(step.Name, step.Id);
            try
            {
                body = step.Handler.FilterBody(Context, body);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                PluginLog.PhaseFailed(logger, step.Name, "body_filter", exception);
            }
        }

        return body;
    }

    public StreamingBodyFilters StartStreamingBody() => new(Context, _downstream.BodyFilter, logger, timing);

    public void Log()
    {
        Context.Phase = PluginPhase.Log;
        using var group = timing?.PluginGroup(_downstream.Log.Length);
        foreach (var step in _downstream.Log)
        {
            using var measurement = timing?.Plugin(step.Name, step.Id);
            try
            {
                step.Handler.Log(Context);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                PluginLog.PhaseFailed(logger, step.Name, "log", exception);
            }
        }
    }

    private async ValueTask RunAccessAsync(string name, ConfiguredHandler? handler)
    {
        if (Context.Exit is not null || handler?.Handler is not IAccessPhase access)
        {
            return;
        }

        using var span = Context.Spans?.Plugin("access", name);
        using var measurement = timing?.Plugin(name, handler.Id);
        try
        {
            await access.AccessAsync(Context);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Fail(name, "access", exception);
        }
    }

    private long Now() => time.GetUtcNow().ToUnixTimeMilliseconds();

    private void Fail(string name, string phase, Exception exception)
    {
        PluginLog.PhaseFailed(logger, name, phase, exception);
        Context.Unexpected = true;
        Context.Exit = new PluginExit(500, UnexpectedError, [], PluginExitKind.Error);
    }
}

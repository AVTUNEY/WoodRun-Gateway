using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.Client;

public sealed class LlmClient
{
    private readonly LlmConfig _config;
    private readonly ILlmDriver _driver;
    private readonly LlmServices _services;
    private readonly LlmHttpOptions _http;
    private readonly ILlmIdentity? _identity;
    private readonly LlmCallRecorder _recorder;

    private LlmClient(LlmConfig config, ILlmDriver driver, LlmServices services, LlmClientOptions options)
    {
        _config = config;
        _driver = driver;
        _services = services;
        _http = options.Http;
        _identity = options.Identity;
        _recorder = new LlmCallRecorder(config, options.PluginName, options.PluginId, services.Time);
    }

    public static LlmResult<LlmClient> Create(LlmConfig config, LlmServices services, LlmClientOptions options)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        return services.Drivers.Find(config.Model.Provider) is { } driver
            ? LlmResults.Ok(new LlmClient(config, driver, services, options))
            : LlmResults.Fail<LlmClient>(LlmDriverRegistry.MissingDriver(config.Model.Provider));
    }

    public async ValueTask<LlmResult<string>> IntrospectBodyAsync(PluginContext context, string request, string systemPrompt, Regex? responseMatch = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        var formatted = _driver.ToFormat(LlmIntrospectionPrompt.Build(_driver, _config.Model, request, systemPrompt), _config.Model, LlmRouteTypes.Chat);
        if (!formatted.IsSuccess)
        {
            return LlmResults.Fail<string>(formatted.Error!);
        }

        var state = AiRequestState.For(context, _services.Time);
        await _recorder.BeforeAsync(context, state, formatted.Value!.Body);
        var subrequest = new LlmSubrequest(CjsonText.Encode(formatted.Value.Body), _config, _http, _identity);
        var answer = await _driver.SubrequestAsync(subrequest, context.Http.RequestAborted);
        if (answer.Error is { } subrequestError)
        {
            return LlmResults.Fail<string>("failed to introspect request with AI service: " + subrequestError);
        }

        var converted = _driver.FromFormat(answer.Body ?? "", _config.Model, _config.RouteType, state.ExecutedFilters);
        if (!converted.IsSuccess)
        {
            return LlmResults.Fail<string>("failed to convert AI response to WoodRun format: " + converted.Error);
        }

        _recorder.After(context, state, converted.Value!);
        return LlmIntrospectionPrompt.ExtractContent(converted.Value!, responseMatch);
    }

    public static Regex ResponsePattern(string pattern) =>
        new(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant);

    public static LlmResult<LlmResponseInstructions> ParseJsonInstructions(string body) => LlmJsonInstructions.Parse(body);

    public static LlmResult<LlmResponseInstructions> ParseJsonInstructions(JsonNode? body) => LlmJsonInstructions.Parse(body);
}

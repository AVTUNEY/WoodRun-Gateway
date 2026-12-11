using Microsoft.Extensions.Logging;
using WoodRun.Llm.Client;

namespace WoodRun.Llm.Drivers;

public sealed record LlmDriverServices(LlmHttp Http, TimeProvider Time, ILoggerFactory LoggerFactory);

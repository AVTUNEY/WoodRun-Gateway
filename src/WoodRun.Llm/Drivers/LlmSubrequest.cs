using WoodRun.Llm.Client;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers;

public sealed record LlmSubrequest(string Body, LlmConfig Config, LlmHttpOptions Http, ILlmIdentity? Identity = null);

using System.Collections.Frozen;

namespace WoodRun.Llm.Adapters;

public sealed class LlmFormatAdapterRegistry
{
    public const string OpenAiFormat = "openai";

    private readonly FrozenDictionary<string, ILlmFormatAdapter> _adapters;

    public LlmFormatAdapterRegistry(IEnumerable<ILlmFormatAdapter> adapters)
    {
        ArgumentNullException.ThrowIfNull(adapters);
        _adapters = adapters.ToFrozenDictionary(static adapter => adapter.FormatId, StringComparer.Ordinal);
    }

    public ILlmFormatAdapter? Find(string formatId) => _adapters.GetValueOrDefault(formatId);

    public static string MissingAdapter(string formatId) =>
        string.Concat("could not instantiate woodrun.llm.adapters.", formatId, " package");
}

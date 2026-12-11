namespace WoodRun.Llm.Adapters;

internal readonly record struct NativeModelPath(string? Model, string? Operation)
{
    public static NativeModelPath From(IReadOnlyDictionary<string, string>? captures, Func<string, (string? Model, string? Operation)> parsePath, string path)
    {
        var model = captures?.GetValueOrDefault("model");
        var operation = captures?.GetValueOrDefault("operation");
        if (model is not null && operation is not null)
        {
            return new NativeModelPath(model, operation);
        }

        var (pathModel, pathOperation) = parsePath(path);
        return new NativeModelPath(pathModel ?? model, pathOperation ?? operation);
    }
}

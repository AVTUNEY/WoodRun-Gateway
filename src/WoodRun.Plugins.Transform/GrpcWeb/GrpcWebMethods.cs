using WoodRun.Core.Protobuf;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal sealed class GrpcWebMethods
{
    private const string MissingPackage = "nil";

    private readonly Dictionary<string, (string Input, string Output)> _byPath = new(StringComparer.Ordinal);

    private GrpcWebMethods(ProtoSchema? schema, string? loadError)
    {
        Schema = schema;
        LoadError = loadError;
    }

    public ProtoSchema? Schema { get; }

    public string? LoadError { get; }

    public static GrpcWebMethods Load(string proto)
    {
        var loaded = ProtoLoader.Load(proto);
        var methods = new GrpcWebMethods(loaded.Schema, loaded.Error);
        foreach (var method in loaded.Schema?.Methods ?? [])
        {
            methods._byPath[$"/{method.Package ?? MissingPackage}.{method.Service}/{method.Name}"] = (method.InputType, method.OutputType);
        }

        return methods;
    }

    public bool TryFind(string path, out string inputType, out string outputType)
    {
        var found = _byPath.TryGetValue(path, out var types);
        (inputType, outputType) = types;
        return found;
    }
}

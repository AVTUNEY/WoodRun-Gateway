namespace WoodRun.Core.Protobuf;

internal sealed class ProtoFileSet(string rootPath)
{
    private readonly string _directory = Path.GetDirectoryName(Path.GetFullPath(rootPath)) ?? "";
    private readonly Dictionary<string, ProtoFile> _loaded = new(StringComparer.Ordinal);
    private readonly List<ProtoFile> _order = [];

    public ProtoLoadResult Load()
    {
        var root = LoadFile(rootPath);
        var resolver = new ProtoTypeResolver(_order);
        if (resolver.ResolveAll() is { } error)
        {
            return new ProtoLoadResult(null, error);
        }

        return new ProtoLoadResult(new ProtoSchema(resolver.Messages, Methods(root)), null);
    }

    private ProtoFile LoadFile(string name)
    {
        if (_loaded.TryGetValue(name, out var existing))
        {
            return existing;
        }

        var source = Find(name) ?? throw new ProtoSyntaxException($"module '{name}' not found");
        var file = ProtoParser.Parse(name, source);
        _loaded[name] = file;
        _order.Add(file);
        foreach (var import in file.Imports)
        {
            LoadFile(import.Name);
        }

        return file;
    }

    private string? Find(string name)
    {
        if (File.Exists(name))
        {
            return File.ReadAllText(name);
        }

        if (ProtoBundledFiles.Read(name) is { } bundled)
        {
            return bundled;
        }

        var local = Path.Combine(_directory, name);
        return File.Exists(local) ? File.ReadAllText(local) : null;
    }

    private List<ProtoRpcMethod> Methods(ProtoFile root)
    {
        var methods = new List<ProtoRpcMethod>();
        Visit(root, methods, new HashSet<string>(StringComparer.Ordinal));
        return methods;
    }

    private void Visit(ProtoFile file, List<ProtoRpcMethod> methods, HashSet<string> visiting)
    {
        if (!visiting.Add(file.Name))
        {
            return;
        }

        foreach (var import in file.Imports)
        {
            if (!import.IsWeak)
            {
                Visit(_loaded[import.Name], methods, visiting);
            }
        }

        foreach (var service in file.Services)
        {
            foreach (var method in service.Methods)
            {
                methods.Add(new ProtoRpcMethod(file.Package, service.Name, method.Name, method.InputType, method.OutputType, method.Options));
            }
        }

        visiting.Remove(file.Name);
    }
}

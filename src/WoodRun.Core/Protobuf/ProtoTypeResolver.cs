namespace WoodRun.Core.Protobuf;

internal sealed class ProtoTypeResolver
{
    private readonly Dictionary<string, ProtoMessage> _messages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ProtoEnum> _enums = new(StringComparer.Ordinal);

    public ProtoTypeResolver(IEnumerable<ProtoFile> files)
    {
        Files = [.. files];
        foreach (var file in Files)
        {
            foreach (var message in file.Messages)
            {
                _messages[message.FullName] = message;
            }

            foreach (var enumeration in file.Enums)
            {
                _enums[enumeration.FullName] = enumeration;
            }
        }
    }

    public IReadOnlyList<ProtoFile> Files { get; }

    public IReadOnlyDictionary<string, ProtoMessage> Messages => _messages;

    public string? ResolveAll()
    {
        foreach (var file in Files)
        {
            foreach (var scope in file.Scopes)
            {
                if (Resolve(scope) is { } error)
                {
                    return $"{file.Name}: {error}";
                }
            }

            foreach (var message in file.Messages)
            {
                SetPacking(message);
            }
        }

        return null;
    }

    private string? Resolve(ProtoTypeScope scope)
    {
        if (scope.Field is { } field)
        {
            var name = Find(scope.Scope, field.TypeName);
            if (name is null)
            {
                return $"unknown type '{field.TypeName}'";
            }

            field.TypeName = name;
            field.Message = _messages.GetValueOrDefault(name);
            field.Enum = _enums.GetValueOrDefault(name);
            field.Kind = field.Message is null ? ProtoValueKind.Enum : ProtoValueKind.Message;
            return null;
        }

        var method = scope.Method!;
        var input = Find(scope.Scope, method.InputType);
        var output = Find(scope.Scope, method.OutputType);
        if (input is null || output is null || !_messages.ContainsKey(input) || !_messages.ContainsKey(output))
        {
            return $"unknown type '{(input is null ? method.InputType : method.OutputType)}'";
        }

        method.InputType = input;
        method.OutputType = output;
        return null;
    }

    private string? Find(string scope, string name)
    {
        if (name.StartsWith('.'))
        {
            return Exists(name) ? name : null;
        }

        var current = scope;
        while (true)
        {
            var candidate = current + "." + name;
            if (Exists(candidate))
            {
                return candidate;
            }

            if (current.Length == 0)
            {
                return null;
            }

            current = current[..Math.Max(current.LastIndexOf('.'), 0)];
        }
    }

    private bool Exists(string name) => _messages.ContainsKey(name) || _enums.ContainsKey(name);

    private static void SetPacking(ProtoMessage message)
    {
        foreach (var field in message.Fields)
        {
            field.Packed ??= message.IsProto3 && field.IsRepeated && !field.IsMap && ProtoScalarTypes.IsPackable(field.Kind);
        }
    }
}

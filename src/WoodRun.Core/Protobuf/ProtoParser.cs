using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoParser
{
    private readonly ProtoTokenCursor _cursor;
    private readonly ProtoFile _file;
    private readonly ProtoMessageParser _messages;

    private ProtoParser(string name, string source)
    {
        _cursor = new ProtoTokenCursor(name, new ProtoLexer(name, source).ReadAll());
        _file = new ProtoFile(name);
        _messages = new ProtoMessageParser(_cursor, _file);
    }

    public static ProtoFile Parse(string name, string source)
    {
        var parser = new ProtoParser(name, source);
        while (!parser._cursor.AtEnd)
        {
            parser.TopLevel();
        }

        return parser._file;
    }

    private string PackageScope => _file.Package is { } package ? "." + package : "";

    private void TopLevel()
    {
        if (_cursor.TryConsume(';'))
        {
            return;
        }

        switch (_cursor.Identifier())
        {
            case "syntax":
                _cursor.Expect('=');
                _file.Syntax = _cursor.QuotedString();
                _cursor.Expect(';');
                break;
            case "package":
                _file.Package = _cursor.FullIdentifier();
                _cursor.Expect(';');
                break;
            case "import":
                Import();
                break;
            case "option":
                ProtoOptionParser.Statement(_cursor, []);
                break;
            case "message":
                _messages.Message(PackageScope);
                break;
            case "enum":
                _messages.Enum(PackageScope);
                break;
            case "extend":
                _messages.Extend(PackageScope);
                break;
            case "service":
                Service();
                break;
            default:
                throw _cursor.Error("top-level statement expected");
        }
    }

    private void Import()
    {
        var isWeak = _cursor.TryConsumeWord("weak");
        _ = isWeak || _cursor.TryConsumeWord("public");
        _file.Imports.Add(new ProtoImport(_cursor.QuotedString(), isWeak));
        _cursor.Expect(';');
    }

    private void Service()
    {
        var service = new ProtoService(_cursor.Identifier());
        _file.Services.Add(service);
        _cursor.Expect('{');
        while (!_cursor.TryConsume('}'))
        {
            if (_cursor.TryConsume(';'))
            {
                continue;
            }

            switch (_cursor.Identifier())
            {
                case "option":
                    ProtoOptionParser.Statement(_cursor, []);
                    break;
                case "rpc":
                    service.Methods.Add(Rpc());
                    break;
                default:
                    throw _cursor.Error("rpc expected");
            }
        }
    }

    private ProtoServiceMethod Rpc()
    {
        var name = _cursor.Identifier();
        var input = RpcType();
        if (!_cursor.TryConsumeWord("returns"))
        {
            throw _cursor.Error("'returns' expected");
        }

        var output = RpcType();
        var method = new ProtoServiceMethod(name, input, output, RpcOptions());
        _file.Scopes.Add(new ProtoTypeScope(PackageScope, null, method));
        return method;
    }

    private string RpcType()
    {
        _cursor.Expect('(');
        if (_cursor.Current.IsWord("stream") && _cursor.PeekAhead(1).Kind == ProtoTokenKind.Identifier)
        {
            _cursor.Next();
        }

        var type = _cursor.FullIdentifier();
        _cursor.Expect(')');
        return type;
    }

    private JsonObject RpcOptions()
    {
        var options = new JsonObject();
        if (!_cursor.TryConsume('{'))
        {
            _cursor.Expect(';');
            return options;
        }

        while (!_cursor.TryConsume('}'))
        {
            if (_cursor.TryConsume(';'))
            {
                continue;
            }

            if (_cursor.Identifier() != "option")
            {
                throw _cursor.Error("option expected");
            }

            ProtoOptionParser.Statement(_cursor, options);
        }

        return options;
    }
}

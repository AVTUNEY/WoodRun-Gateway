using System.Text;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed partial class MultipartForm
{
    private readonly List<(string Name, List<string> Headers, string Value)> _parts = [];

    private MultipartForm(string? boundary) => Boundary = boundary;

    public string? Boundary { get; }

    public static MultipartForm Parse(string body, string? contentType)
    {
        var boundary = contentType is not null && BoundaryParameter().Match(contentType) is { Success: true } match ? Unquote(match.Groups[1].Value) : null;
        var form = new MultipartForm(boundary is { Length: > 0 } ? boundary : null);
        if (form.Boundary is null)
        {
            return form;
        }

        foreach (var section in body.Split("--" + form.Boundary).Skip(1))
        {
            if (section.StartsWith("--", StringComparison.Ordinal))
            {
                break;
            }

            var split = section.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (split < 0)
            {
                continue;
            }

            var headers = section[..split].Split("\r\n", StringSplitOptions.RemoveEmptyEntries).ToList();
            var value = section[(split + 4)..];
            value = value.EndsWith("\r\n", StringComparison.Ordinal) ? value[..^2] : value;
            if (headers.Select(static header => NameParameter().Match(header)).FirstOrDefault(static match => match.Success) is { } name)
            {
                form._parts.Add((name.Groups[1].Value, headers, value));
            }
        }

        return form;
    }

    public bool Has(string name) => _parts.Exists(part => part.Name == name);

    public string? Get(string name) => _parts.Find(part => part.Name == name) is { Name: not null } part ? part.Value : null;

    public void Delete(string name) => _parts.RemoveAll(part => part.Name == name);

    public void SetSimple(string name, string value)
    {
        var part = (name, new List<string> { $"Content-Disposition: form-data; name=\"{name}\"" }, value);
        var index = _parts.FindIndex(existing => existing.Name == name);
        if (index < 0)
        {
            _parts.Add(part);
            return;
        }

        _parts[index] = part;
    }

    public override string ToString()
    {
        if (_parts.Count == 0)
        {
            return "";
        }

        var output = new StringBuilder();
        foreach (var (_, headers, value) in _parts)
        {
            output.Append("--").Append(Boundary).Append("\r\n");
            headers.ForEach(header => output.Append(header).Append("\r\n"));
            output.Append("\r\n").Append(value).Append("\r\n");
        }

        return output.Append("--").Append(Boundary).Append("--\r\n").ToString();
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')) ? value[1..^1] : value;

    [GeneratedRegex(@";\s*boundary=(\S+)", RegexOptions.CultureInvariant)]
    private static partial Regex BoundaryParameter();

    [GeneratedRegex("^[Cc]ontent-[Dd]isposition:.*;\\s*[Nn][Aa][Mm][Ee]=\"([^\"]*)\"", RegexOptions.CultureInvariant)]
    private static partial Regex NameParameter();
}

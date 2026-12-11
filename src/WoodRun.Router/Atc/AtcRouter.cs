using WoodRun.Router.Atc.Ast;
using WoodRun.Router.Atc.Runtime;
using WoodRun.Router.Atc.Semantics;

namespace WoodRun.Router.Atc;

public sealed class AtcRouter(AtcSchema schema)
{
    private readonly List<AtcMatcher> _matchers = [];

    public IReadOnlyList<AtcMatcher> Matchers => _matchers;

    public string? AddMatcher(ulong priority, string id, string source)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (_matchers.Exists(matcher => matcher.Priority == priority && matcher.Id == id))
        {
            return "UUID already exists";
        }

        var validation = AtcValidation.Run(source, schema);
        if (validation.Expression is not { } expression)
        {
            return validation.Error;
        }

        var matcher = new AtcMatcher(priority, id, expression, validation.Fields);
        var index = _matchers.FindIndex(existing => AtcMatcher.Order(matcher, existing) < 0);
        _matchers.Insert(index < 0 ? _matchers.Count : index, matcher);
        return null;
    }

    public AtcMatch? Execute(AtcContext context)
    {
        foreach (var matcher in _matchers)
        {
            var match = new AtcMatch();
            if (AtcInterpreter.Execute(matcher.Expression, context, match))
            {
                match.Id = matcher.Id;
                return match;
            }
        }

        return null;
    }
}

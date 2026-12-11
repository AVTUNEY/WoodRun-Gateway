using System.Text;
using WoodRun.Core.Ids;

namespace WoodRun.Router.Transform;

public static class PathGroups
{
    private const string SplitNamespace = "7f145bf9-0dce-4f91-98eb-debbce4b9f6b";

    public static IReadOnlyList<RouteMatchFields> Split(RouteMatchFields route)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (route.Paths is not { Count: > 1 } paths || route.Expression is not null)
        {
            return [route];
        }

        var groups = new List<List<string>>();
        var byKey = new Dictionary<int, int>();
        foreach (var path in paths)
        {
            var key = TraditionalExpression.IsRegexPath(path) ? 0 : Encoding.UTF8.GetByteCount(path);
            if (byKey.TryGetValue(key, out var index))
            {
                groups[index].Add(path);
                continue;
            }

            byKey[key] = groups.Count;
            groups.Add([path]);
        }

        if (groups.Count == 1)
        {
            return [route];
        }

        return [.. groups.Select((group, index) => route with
        {
            Id = UuidV5.Create(SplitNamespace, route.Id + "#" + (index + 1)),
            Paths = group,
            OriginalId = route.Id,
        })];
    }
}

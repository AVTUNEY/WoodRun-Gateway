using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Entities;

public static class SchemaTopologicalSort
{
    public const string CycleError = "Cycle detected, cannot sort topologically";

    private const string WorkspacesName = "workspaces";
    private const int OtherScore = 0;
    private const int CoreScore = 1;
    private const int WorkspacesScore = 2;

    public static (IReadOnlyList<EntitySchema>? Sorted, string? Error) Sort(IReadOnlyList<EntitySchema> schemas)
    {
        ArgumentNullException.ThrowIfNull(schemas);
        var byName = schemas.GroupBy(static schema => schema.Name ?? "", StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Last(), StringComparer.Ordinal);
        var ordered = schemas.Order(Comparer<EntitySchema>.Create(CompareCoreFirst)).ToList();
        var pointingTo = new Dictionary<EntitySchema, List<EntitySchema>>();
        foreach (var source in ordered)
        {
            foreach (var destination in Neighbors(source, byName))
            {
                if (!pointingTo.TryGetValue(destination, out var sources))
                {
                    sources = [];
                    pointingTo[destination] = sources;
                }

                sources.Add(source);
            }
        }

        return new TopologicalVisit(pointingTo).Run(ordered);
    }

    private static int CompareCoreFirst(EntitySchema? left, EntitySchema? right)
    {
        var leftScore = Score(left?.Name);
        var rightScore = Score(right?.Name);
        if (leftScore != rightScore)
        {
            return leftScore.CompareTo(rightScore);
        }

        return string.CompareOrdinal(right?.Name, left?.Name);
    }

    private static int Score(string? name) => name switch
    {
        WorkspacesName => WorkspacesScore,
        not null when EntitySchemas.CoreEntityNames.Contains(name) => CoreScore,
        _ => OtherScore,
    };

    private static IEnumerable<EntitySchema> Neighbors(EntitySchema schema, Dictionary<string, EntitySchema> byName) =>
        schema.Fields
            .Where(static field => field.Type == FieldType.Foreign && field.Reference is not null)
            .Select(field => byName.GetValueOrDefault(field.Reference!))
            .OfType<EntitySchema>();

    private sealed class TopologicalVisit(Dictionary<EntitySchema, List<EntitySchema>> pointingTo)
    {
        private readonly HashSet<EntitySchema> _visited = [];
        private readonly HashSet<EntitySchema> _marked = [];
        private readonly List<EntitySchema> _sorted = [];

        public (IReadOnlyList<EntitySchema>? Sorted, string? Error) Run(IReadOnlyList<EntitySchema> ordered)
        {
            foreach (var current in ordered)
            {
                if (!_visited.Contains(current) && !_marked.Contains(current) && !Visit(current))
                {
                    return (null, CycleError);
                }
            }

            return (_sorted, null);
        }

        private bool Visit(EntitySchema current)
        {
            if (_visited.Contains(current))
            {
                return true;
            }

            if (!_marked.Add(current))
            {
                return false;
            }

            foreach (var neighbor in pointingTo.GetValueOrDefault(current) ?? [])
            {
                if (!Visit(neighbor))
                {
                    return false;
                }
            }

            _marked.Remove(current);
            _visited.Add(current);
            _sorted.Insert(0, current);
            return true;
        }
    }
}

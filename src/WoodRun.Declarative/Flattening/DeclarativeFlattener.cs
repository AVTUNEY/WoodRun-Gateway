using System.Text.Json.Nodes;
using WoodRun.Declarative.Ids;
using WoodRun.Declarative.Schema;
using WoodRun.Schema;

namespace WoodRun.Declarative.Flattening;

internal sealed class DeclarativeFlattener(DeclarativeSchema schema, Lazy<DeclarativeSchema> fullSchema, EntityIdGenerator ids)
{
    public FlattenResult Flatten(JsonObject input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.ContainsKey(DeclarativeSchema.TransformField))
        {
            input[DeclarativeSchema.TransformField] = true;
        }

        var validation = schema.Schema.Validate(input);
        if (!validation.IsValid)
        {
            new IdGeneration(schema, ids).PopulateIdsForValidation(input);
            var full = fullSchema.Value.Schema.Validate(input);
            if (!full.IsValid)
            {
                return FlattenResult.Fail(ErrorTrees.Merge(full.Errors!, ErrorTrees.ExtractNullErrors(validation.Errors!)));
            }
        }

        new IdGeneration(schema, ids).GenerateIds(input);
        var processed = schema.Schema.ProcessAutoFields(input, ProcessContext.Insert);
        if (processed.Data is null)
        {
            return FlattenResult.Fail(processed.Errors!);
        }

        var (index, referenceErrors) = ReferenceValidator.Validate(schema, processed.Data);
        if (index is null)
        {
            return FlattenResult.Fail(referenceErrors!);
        }

        var (entities, uniquenessErrors) = new FlatEntityBuilder(schema, index).Build();
        return entities is null
            ? FlattenResult.Fail(uniquenessErrors!)
            : new FlattenResult(entities, Meta(processed.Data), null);
    }

    private static JsonObject Meta(JsonObject processed) =>
        new(processed
            .Where(static property => property.Key.StartsWith(DeclarativeSchema.MetaPrefix, StringComparison.Ordinal))
            .Select(static property => KeyValuePair.Create(property.Key, property.Value?.DeepClone())));
}

using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Tests.ErrorFlattening;

public sealed class DeclarativeConfigFlattenedTests
{
    private static readonly string[] _pluginCredentialEntities =
        ["acls", "basicauth_credentials", "hmacauth_credentials", "jwt_secrets", "keyauth_credentials", "oauth2_credentials"];

    private readonly ForeignRelationships _relationships = CreateRelationships();

    [Fact(DisplayName = "flattens dbless errors into a single array")]
    public void Flattens_dbless_errors_into_a_single_array()
    {
        var vectors = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "error-flattening.json")))!.AsArray();
        Assert.Equal(11, vectors.Count);
        foreach (var vector in vectors)
        {
            var input = vector!["input"]!;
            var got = Flatten(ErrorTreeJson.Read(input["err_t"]), input["config"]!.AsObject());
            var remaining = got.FlattenedErrors!.Select(static entry => entry!).ToList();
            foreach (var expected in vector["output"]!["err_t"]!["flattened_errors"]!.AsArray())
            {
                var found = remaining.FirstOrDefault(candidate => SameEntity(expected!, candidate));
                Assert.True(found is not null, $"missing flattened error {expected!.ToJsonString()}");
                remaining.Remove(found);
                DeclarativeTestKit.SameJson(expected!.ToJsonString(), found);
            }

            Assert.Empty(remaining);
        }
    }

    [Fact(DisplayName = "retains errors that it does not understand how to flatten")]
    public void Retains_errors_that_it_does_not_understand_how_to_flatten()
    {
        var input = new ErrorTree();
        var foo = new ErrorTree();
        foo.Set(2, "some error");
        input.Set("foo", foo);

        var error = Flatten(input, []);

        Assert.Empty(error.FlattenedErrors!);
        DeclarativeTestKit.SameJson("""{"foo":[null,"some error"]}""", error.ToJson()["fields"]);
    }

    [Fact(DisplayName = "ensures that `flattened_errors` encodes to a JSON array when empty")]
    public void Ensures_that_flattened_errors_encodes_to_a_json_array_when_empty()
    {
        var error = Flatten(new ErrorTree(), []);

        Assert.Empty(error.FlattenedErrors!);
        Assert.Equal("[]", error.ToJson()["flattened_errors"]!.ToJsonString());
    }

    [Fact(DisplayName = "throws for invalid inputs")]
    public void Throws_for_invalid_inputs()
    {
        var loader = DeclarativeTestKit.CreateLoader();

        Assert.Throws<ArgumentNullException>(() => loader.CreateFlattenedError(null!, []));
        Assert.Throws<ArgumentNullException>(() => loader.CreateFlattenedError(new ErrorTree(), null!));
    }

    private static bool SameEntity(JsonNode expected, JsonNode candidate) =>
        JsonNode.DeepEquals(expected["entity_type"], candidate["entity_type"])
        && JsonNode.DeepEquals(expected["entity_name"], candidate["entity_name"])
        && JsonNode.DeepEquals(expected["entity_id"], candidate["entity_id"])
        && JsonNode.DeepEquals(expected["entity_tags"], candidate["entity_tags"]);

    private static ForeignRelationships CreateRelationships()
    {
        var relationships = new ForeignRelationships(DeclarativeSchema.Build(EntitySchemas.Build(), includeForeign: false));
        foreach (var entity in _pluginCredentialEntities)
        {
            relationships.Add(new ForeignRelationship("consumer", entity, "consumers"));
        }

        return relationships;
    }

    private DeclarativeError Flatten(ErrorTree errors, JsonObject input)
    {
        var flattened = ErrorFlattener.Flatten(_relationships, input, errors);
        return DeclarativeError.Flattened(errors, flattened);
    }
}

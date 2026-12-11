using WoodRun.Declarative.Loading;
using static WoodRun.Declarative.Tests.Flatten.ExpectedEntities;

namespace WoodRun.Declarative.Tests.Flatten;

public sealed class FlattenUpstreamTests
{
    private readonly DeclarativeConfigLoader _loader = DeclarativeTestKit.CreateLoader();

    [Fact(DisplayName = "identical targets")]
    public void Identical_targets()
    {
        var result = _loader.Flatten(DeclarativeTestKit.Yaml("""
            _format_version: '1.1'
            upstreams:
            - name: first-upstream
              targets:
              - target: 127.0.0.1:6661
                weight: 1
            - name: second-upstream
              targets:
              - target: 127.0.0.1:6661
                weight: 1
            """));

        var target = TargetWith("""{"target":"127.0.0.1:6661"}""");
        var targets = Idempotent.Of(result.Entities)["targets"]!;
        DeclarativeTestKit.SameJson(Idempotent.Normalize(new JsonArray(target, target.DeepClone()))!.ToJsonString(), targets);
        var ids = result.Entities!["targets"].Keys.ToList();
        Assert.Equal(2, ids.Distinct().Count());
    }
}

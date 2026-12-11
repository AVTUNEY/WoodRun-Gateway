using WoodRun.Core.Ids;
using WoodRun.Declarative.Ids;

namespace WoodRun.Declarative.Tests.Ids;

public sealed class UuidV5Tests
{
    [Theory]
    [InlineData("e6ebd542-06ae-11e6-8e82-bba81706b27d", "hello", "4850816f-1658-5890-8bfd-1ed14251f1f0")]
    [InlineData("e6ebd542-06ae-11e6-8e82-bba81706b27d", "foobar", "c9be99fc-326b-5066-bdba-dcd31a6d01ab")]
    [InlineData("6ba7b810-9dad-11d1-80b4-00c04fd430c8", "python.org", "886313e1-3b8a-5372-9b90-0c9aee199e5d")]
    public void Creates_rfc_4122_version_5_ids(string namespaceId, string name, string expected) =>
        Assert.Equal(expected, UuidV5.Create(namespaceId, name));

    [Theory]
    [InlineData("services", "no-host", "60de8265-6836-55a8-9c76-7fca6719b157")]
    [InlineData("services", "echo", "adbd70b3-4224-5183-a52a-179d7b34ab5b")]
    [InlineData("routes", "bad-method", "891ac27b-25d5-5c79-a2f2-a18d9aa4af54")]
    [InlineData("upstreams", "up1", "85b92587-e1f9-522f-9495-6e2d3b1f379e")]
    [InlineData("targets", "targets:*:85b92587-e1f9-522f-9495-6e2d3b1f379e:10.0.0.1:80", "5b87a0b8-0097-5332-95ad-aff4b440f7bf")]
    public void Generates_the_reference_entity_ids(string entity, string key, string expected) =>
        Assert.Equal(expected, new EntityIdGenerator().Generate(entity, key));

    [Fact]
    public void Rejects_a_namespace_that_is_not_a_uuid() =>
        Assert.Throws<ArgumentException>(() => UuidV5.Create("not-a-uuid", "name"));
}

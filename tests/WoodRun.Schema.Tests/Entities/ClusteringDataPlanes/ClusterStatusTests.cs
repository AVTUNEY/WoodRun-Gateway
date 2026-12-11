using WoodRun.Schema.Entities.ClusteringDataPlanes;

namespace WoodRun.Schema.Tests.Entities.ClusteringDataPlanes;

public sealed class ClusterStatusTests
{
    private readonly EntitySchema _dataPlanes = EntityTestSchemas.Entity(new SchemaRegistry(), ClusteringDataPlanesDefinition.Definition);

    [Fact(DisplayName = "does not have a cache_key")]
    public void Does_not_have_a_cache_key() => Assert.Null(_dataPlanes.Definition.CacheKey);

    [Fact(DisplayName = "checks for required fields")]
    public void Checks_for_required_fields()
    {
        var errors = Validate("{}").Errors!;

        Assert.Equal("required field missing", errors.GetMessage("hostname"));
        Assert.Equal("required field missing", errors.GetMessage("ip"));
    }

    [Fact(DisplayName = "checks for field types")]
    public void Checks_for_field_types()
    {
        var errors = Validate("""{"ip": "aabbccdd", "hostname": "!"}""").Errors!;

        Assert.Equal("invalid value: !", errors.GetMessage("hostname"));
        Assert.Equal("not an ip address: aabbccdd", errors.GetMessage("ip"));
    }

    [Fact(DisplayName = "rejects incorrect hash length")]
    public void Rejects_incorrect_hash_length() => Assert.Equal(
        "length must be 32",
        Validate("""{"ip": "127.0.0.1", "hostname": "dp.example.com", "config_hash": "aaa"}""").Errors!.GetMessage("config_hash"));

    [Fact(DisplayName = "rejects incorrect sync status")]
    public void Rejects_incorrect_sync_status() => Assert.Equal(
        "expected one of: unknown, normal, woodrun_version_incompatible, plugin_set_incompatible, plugin_version_incompatible, filter_set_incompatible",
        Validate("""{"sync_status": "aaa"}""").Errors!.GetMessage("sync_status"));

    [Fact(DisplayName = "accepts correct value")]
    public void Accepts_correct_value() => ErrorAssert.Valid(Validate("""{"ip": "127.0.0.1", "hostname": "dp.example.com"}"""));

    [Fact(DisplayName = "accepts labels")]
    public void Accepts_labels() => ErrorAssert.Valid(Validate("""
        {"ip": "127.0.0.1", "hostname": "dp.example.com", "labels": {"deployment": "mycloud", "region": "us-east-1"}}
        """));

    [Fact(DisplayName = "accepts cert details")]
    public void Accepts_cert_details() => ErrorAssert.Valid(Validate("""
        {"ip": "127.0.0.1", "hostname": "dp.example.com", "cert_details": {"expiry_timestamp": 1897136778}}
        """));

    private ValidationResult Validate(string json) => EntityTestSchemas.InsertAndValidate(_dataPlanes, json);
}

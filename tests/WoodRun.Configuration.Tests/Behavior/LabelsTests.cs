using System.Text.RegularExpressions;
using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class LabelsTests
{
    private const string PatternError = ".+ is invalid. Must match pattern: .+";
    private const string SizeError = ".* must have between 1 and [0-9]+ characters";
    private const string InvalidKey = "label key validation failed: ";
    private const string InvalidValue = "label value validation failed: ";

    [Theory]
    [InlineData("deployment:mycloud,region:us-east-1")]
    [InlineData("label_0_name:label-1-value,label-1-name:label_1_value")]
    [InlineData("MY-LaB3L.nam_e:my_lA831..val")]
    [InlineData("super_woodrun:yey")]
    [InlineData("best_gateway:woodrun")]
    [InlineData("This_Key_Is_Just_The_Right_Maximum_Length_To_Pass_TheValidation:value")]
    [InlineData("key:This_Val_Is_Just_The_Right_Maximum_Length_To_Pass_TheValidation")]
    public void Load_AcceptsValidLabels(string labels)
    {
        var configuration = TestConfiguration.LoadValid(overrides: DataPlane(labels));

        Assert.NotEmpty(configuration.Cluster.DataPlaneLabels);
    }

    [Theory]
    [InlineData("t:h,e:s,E:a,r:e,T:o,o:m,a:n,y:l,A:b,ee:l,S:s", "labels validation failed: count exceeded [0-9]+ max elements")]
    [InlineData("_must:start", InvalidKey + PatternError)]
    [InlineData("and:.end", InvalidValue + PatternError)]
    [InlineData("with-:alpha", InvalidKey + PatternError)]
    [InlineData("numeric:characters_", InvalidValue + PatternError)]
    [InlineData("woodrun_key:is_reserved", InvalidKey + PatternError)]
    [InlineData("invalid!@chars:fail", InvalidKey + PatternError)]
    [InlineData("the:val!dation", InvalidValue + PatternError)]
    [InlineData("lonelykeywithnoval:", InvalidValue + SizeError)]
    [InlineData("__look_this_key_is_way_too_long_no_way_it_will_pass_validation__:value", InvalidKey + SizeError)]
    [InlineData("key:__look_this_val_is_way_too_long_no_way_it_will_pass_validation__", InvalidValue + SizeError)]
    [InlineData("key", InvalidKey + SizeError)]
    public void Load_RejectsInvalidLabels(string labels, string error)
    {
        var result = TestConfiguration.Load(overrides: DataPlane(labels));

        Assert.NotNull(result.Error);
        Assert.Matches(new Regex(error), result.Error);
    }

    private static Dictionary<string, ConfigurationValue> DataPlane(string labels) => new()
    {
        ["role"] = "data_plane",
        ["database"] = "off",
        ["cluster_cert"] = TestConfiguration.ClusteringCertificate,
        ["cluster_cert_key"] = TestConfiguration.ClusteringKey,
        ["cluster_dp_labels"] = labels,
    };
}

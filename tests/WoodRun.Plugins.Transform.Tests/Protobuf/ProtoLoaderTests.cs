using System.Text.Json.Nodes;
using WoodRun.Core.Protobuf;
using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.Protobuf;

public sealed class ProtoLoaderTests
{
    [Fact(DisplayName = "grpc tools visits service methods")]
    public void Visits_service_methods() =>
        Assert.Equal(["HelloService.SayHello", "HelloService.UnknownMethod"], MethodNames("helloworld.proto"));

    [Fact(DisplayName = "grpc tools visits imported methods")]
    public void Visits_imported_methods() =>
        Assert.Equal(["HelloService.SayHello", "HelloService.UnknownMethod", "Own.Open"], MethodNames("direct_imports.proto"));

    [Fact(DisplayName = "grpc tools imports recursively")]
    public void Imports_recursively() =>
        Assert.Equal(["HelloService.SayHello", "HelloService.UnknownMethod", "Own.Open", "Added.Final"], MethodNames("second_level_imports.proto"));

    [Fact]
    public void Resolves_rpc_types_to_fully_qualified_names()
    {
        var method = Load("targetservice.proto").Methods.Single(static method => method.Name == "BounceIt");

        Assert.Equal("targetservice", method.Package);
        Assert.Equal(".targetservice.BallIn", method.InputType);
        Assert.Equal(".targetservice.BallOut", method.OutputType);
    }

    [Fact]
    public void Keeps_a_missing_package_as_null()
    {
        var method = Load("direct_imports.proto").Methods.Single(static method => method.Name == "Open");

        Assert.Null(method.Package);
        Assert.Equal(".hello.HelloRequest", method.InputType);
    }

    [Fact]
    public void Parses_http_rules_with_comments_and_nested_bindings()
    {
        var options = Load("targetservice.proto").Methods.Single(static method => method.Name == "SayHello").Options;

        var expected = """
            {"google.api.http":{"get":"/v1/messages/{greeting}","additional_bindings":{"get":"/v1/messages/legacy/{greeting=**}","additional_bindings":{"post":"/v1/messages/"}},"body":"*"}}
            """;
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), options), RawJson.Of(options));
    }

    [Fact]
    public void Resolves_bundled_well_known_types()
    {
        var schema = Load("targetservice.proto");

        Assert.True(schema.HasMessage(".google.protobuf.Timestamp"));
        Assert.True(schema.HasMessage(".google.api.HttpRule"));
        Assert.Equal(".google.protobuf.Timestamp", schema.FieldTypeName(".targetservice.BallIn", "when"));
        Assert.Equal("bool", schema.FieldTypeName(".targetservice.HelloRequest", "boolean_test"));
        Assert.Null(schema.FieldTypeName(".targetservice.HelloRequest", "unknown"));
        Assert.Null(schema.FieldTypeName("string", "x"));
    }

    [Fact]
    public void Reports_a_missing_import()
    {
        using var directory = new GrpcProtoDirectory();

        var loaded = ProtoLoader.Load(directory.Write("broken.proto", """syntax = "proto3"; import "missing/thing.proto";"""));

        Assert.False(loaded.IsLoaded);
        Assert.Equal("module 'missing/thing.proto' not found", loaded.Error);
    }

    [Fact]
    public void Reports_a_syntax_error_with_its_line()
    {
        using var directory = new GrpcProtoDirectory();
        var path = directory.Write("broken.proto", "syntax = \"proto3\";\nmessage A {\n  string = 1;\n}\n");

        var loaded = ProtoLoader.Load(path);

        Assert.False(loaded.IsLoaded);
        Assert.StartsWith(path + ":3: ", loaded.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Reports_an_unknown_type()
    {
        using var directory = new GrpcProtoDirectory();

        var loaded = ProtoLoader.Load(directory.Write("broken.proto", """syntax = "proto3"; message A { Missing b = 1; }"""));

        Assert.False(loaded.IsLoaded);
        Assert.EndsWith("unknown type 'Missing'", loaded.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Resolves_nested_types_from_the_innermost_scope()
    {
        using var directory = new GrpcProtoDirectory();

        var schema = directory.Load("""
            syntax = "proto3";
            package outer.pkg;
            message Inner { int32 a = 1; }
            message Holder {
              message Inner { string b = 1; }
              Inner nested = 1;
              .outer.pkg.Inner top = 2;
              pkg.Inner relative = 3;
              map<string, Inner> by_name = 4;
              oneof choice { string text = 5; int32 number = 6; }
              reserved 10 to 12;
              extensions 100 to max;
            }
            """);

        Assert.Equal(".outer.pkg.Holder.Inner", schema.FieldTypeName(".outer.pkg.Holder", "nested"));
        Assert.Equal(".outer.pkg.Inner", schema.FieldTypeName(".outer.pkg.Holder", "top"));
        Assert.Equal(".outer.pkg.Inner", schema.FieldTypeName(".outer.pkg.Holder", "relative"));
        Assert.Equal(".outer.pkg.Holder.ByNameEntry", schema.FieldTypeName(".outer.pkg.Holder", "by_name"));
        Assert.Equal("int32", schema.FieldTypeName(".outer.pkg.Holder", "number"));
    }

    private static ProtoSchema Load(string name)
    {
        var loaded = ProtoLoader.Load(GrpcFixtureFiles.Path(name));
        Assert.True(loaded.IsLoaded, loaded.Error);
        return loaded.Schema!;
    }

    private static string[] MethodNames(string name) => [.. Load(name).Methods.Select(static method => $"{method.Service}.{method.Name}")];
}

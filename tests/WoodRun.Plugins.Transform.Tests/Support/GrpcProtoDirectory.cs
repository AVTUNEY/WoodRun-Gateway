using WoodRun.Core.Protobuf;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class GrpcProtoDirectory : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("woodrun-proto-tests-").FullName;

    public string Write(string name, string source)
    {
        var path = Path.Combine(_root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, source);
        return path;
    }

    public ProtoSchema Load(string source)
    {
        var loaded = ProtoLoader.Load(Write("test.proto", source));
        Assert.True(loaded.IsLoaded, loaded.Error);
        return loaded.Schema!;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}

using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Validations;

public sealed class ValidationsTests
{
    private const string HttpListenUsage = "must be of form: [off] | <ip>:<port> [ssl] [http2] [proxy_protocol] [deferred] [bind] [reuseport] [backlog=%d+] [ipv6only=on] [ipv6only=off] [so_keepalive=on] [so_keepalive=off] [so_keepalive=%w*:%w*:%d*], [... next entry ...]";

    [Fact]
    public void Load_EnforcesPropertyTypes()
    {
        var result = TestConfiguration.Load(overrides: new() { ["lua_package_path"] = 123 });

        Assert.Equal("lua_package_path is not a string: '123'", result.Error);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_EnforcesEnums()
    {
        var result = TestConfiguration.Load(overrides: new() { ["database"] = "mysql" });
        Assert.Equal("database has an invalid value: 'mysql' (postgres, cassandra, off)", result.Error);
        Assert.Null(result.Configuration);

        result = TestConfiguration.Load(overrides: new() { ["worker_consistency"] = "magical" });
        Assert.Equal("worker_consistency has an invalid value: 'magical' (strict, eventual)", result.Error);
        Assert.Null(result.Configuration);
    }

    [Theory]
    [InlineData("admin_listen", "127.0.0.1")]
    [InlineData("proxy_listen", "127.0.0.1")]
    [InlineData("admin_gui_listen", "127.0.0.1")]
    [InlineData("admin_listen", "")]
    [InlineData("proxy_listen", "")]
    [InlineData("admin_gui_listen", "")]
    public void Load_EnforcesListenAddressFormat(string property, string value)
    {
        var result = TestConfiguration.Load(overrides: new() { [property] = value });

        Assert.Null(result.Configuration);
        Assert.Equal(property + " " + HttpListenUsage, result.Error);
    }

    [Theory]
    [InlineData("without-leading-slash", 1)]
    [InlineData("/with-trailing-slash/", 1)]
    [InlineData("/with!invalid$characters", 1)]
    [InlineData("/with//many///continuous////slashes", 1)]
    [InlineData("with!invalid$characters-but-no-leading-slashes", 2)]
    public void Load_EnforcesAdminGuiPathValues(string path, int expectedErrors)
    {
        var result = TestConfiguration.Load(overrides: new() { ["admin_gui_path"] = path });

        Assert.Equal(expectedErrors, result.Errors.Length);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_AcceptsAValidAdminGuiPath()
    {
        var result = TestConfiguration.Load(overrides: new() { ["admin_gui_path"] = "/woodrun/manager" });

        Assert.Empty(result.Errors);
        Assert.NotNull(result.Configuration);
    }

    [Fact]
    public void Load_RejectsAnInvalidNodeId()
    {
        var result = TestConfiguration.Load(overrides: new() { ["node_id"] = "foobar" });

        Assert.Equal("node_id must be a valid UUID", result.Error);
        Assert.Null(result.Configuration);
    }

    [Fact]
    public void Load_AcceptsAValidUuidAsNodeId()
    {
        var result = TestConfiguration.Load(overrides: new() { ["node_id"] = "8b7de2ba-0477-4667-a811-8bca46073ca9" });

        Assert.Null(result.Error);
        Assert.Equal("8b7de2ba-0477-4667-a811-8bca46073ca9", result.Configuration!.Runtime.NodeId);
    }

    [Fact]
    public void Load_RejectsUnknownHeaders()
    {
        var result = TestConfiguration.Load(overrides: new() { ["headers"] = "server_tokens,Foo-Bar" });

        Assert.Null(result.Configuration);
        Assert.Equal("headers: invalid entry 'Foo-Bar'", result.Error);
    }

    [Fact]
    public void Load_HonorsTheGivenPath_EvenIfADefaultFileExists()
    {
        var fileSystem = TestConfiguration.CreateFileSystem().AddFile("/etc/woodrun/woodrun.conf", "database = off\n");

        var configuration = TestConfiguration.LoadValid(TestConfiguration.TestConfPath, fileSystem: fileSystem);

        Assert.Equal("postgres", configuration.Database.Database);
    }

    [Fact]
    public void Load_ReadsTheDefaultFile_WhenNoPathIsGiven()
    {
        var fileSystem = TestConfiguration.CreateFileSystem().AddFile("/etc/woodrun.conf", "database = off\n");

        var configuration = TestConfiguration.LoadValid(fileSystem: fileSystem);

        Assert.Equal("off", configuration.Database.Database);
    }

    [Fact]
    public void Load_WarnsWhenTheManagerIsEnabledButTheAdminApiIsNot()
    {
        const string Warning = "WoodRun Manager won't be functional because the Admin API is not listened on any interface";

        Assert.DoesNotContain(Warning, Warnings("off", "off"));
        Assert.DoesNotContain(Warning, Warnings("localhost:8001", "off"));
        Assert.DoesNotContain(Warning, Warnings("localhost:8001", "localhost:8002"));
        Assert.Contains(Warning, Warnings("off", "localhost:8002"));
    }

    private static string[] Warnings(string adminListen, string adminGuiListen) =>
        [.. TestConfiguration.LoadValid(overrides: new() { ["admin_listen"] = adminListen, ["admin_gui_listen"] = adminGuiListen }).Warnings];
}

namespace WoodRun.Schema.Tests.Entities;

internal static class TestNames
{
    public const string InvalidUtf8 = "i헍\uDD95";

    public static IReadOnlyList<string> Invalid { get; } = ["examp:le", "examp;le", "examp/le", "examp le", InvalidUtf8];

    public static IReadOnlyList<string> Valid { get; } =
        ["example", "EXAMPLE", "exa.mp.le", "3x4mp13", "3x4-mp-13", "3x4_mp_13", "~3x4~mp~13", "~3..x4~.M-p~1__3_", "孔", "Конг", "🦍"];

    public static IReadOnlyList<string> InvalidHosts { get; } =
    [
        "/example", ".example", "example:", "mock;bin", "example.com/org", "example-.org", "example.org-",
        "hello..example.com", "hello-.example.com",
    ];

    public static IReadOnlyList<string> ValidHosts { get; } =
    [
        "hello.com", "hello.fr", "test.hello.com", "1991.io", "hello.COM", "HELLO.com", "123helloWORLD.com", "example.123",
        "example-api.com", "hello.abcd", "example_api.com", "localhost",
        "3B-ww4c5e180e575a65lsy2b", "-with-SUPER-MONKEYS-pc58ag80a8qai00g7n9n", "Hello-Another-Way--fc4qua05auwb3674vfr0b",
        "2-u9tlzr9756bt3uc0v", "MajiKoi5-783gue6qz075azm5e", "de-jg4avhby1noc0d", "d9juau41awczczp",
    ];
}

namespace WoodRun.Data.Postgres.Tests.Entities;

internal static class TestCertificates
{
    public const string Certificate = """
        -----BEGIN CERTIFICATE-----
        MIIBjDCCATGgAwIBAgIUOYtHIvRWGvfxmKRnDARHYbBhhKAwCgYIKoZIzj0EAwIw
        GzEZMBcGA1UEAwwQYXBpLmV4YW1wbGUudGVzdDAeFw0yNjEyMDkyMTE2NThaFw0z
        NjEyMDYyMTE2NThaMBsxGTAXBgNVBAMMEGFwaS5leGFtcGxlLnRlc3QwWTATBgcq
        hkjOPQIBBggqhkjOPQMBBwNCAATS31XoNML0HlJBQjQC3IX4oM7kLbJkd+0eHfjm
        DIGq4FrtbOw0jIMqtGwJnc6k2uBCdh+KE8Uy8X+xOuEAXz3Lo1MwUTAdBgNVHQ4E
        FgQU7B+huacETA77+CVPhMZUufcC1NMwHwYDVR0jBBgwFoAU7B+huacETA77+CVP
        hMZUufcC1NMwDwYDVR0TAQH/BAUwAwEB/zAKBggqhkjOPQQDAgNJADBGAiEA5dvz
        zSkrQhfJ22wf5Kxz3+scbOks5MW3XrffRV+fPAoCIQDKfQsesvKZc7C/9+6g4V8P
        q66dlNjCzCScHxGu1eQ75A==
        -----END CERTIFICATE-----
        """;

    public const string Key = """
        -----BEGIN PRIVATE KEY-----
        MIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQgzkCeHjfryDeJ6XTa
        HZmadEXXplExBzG4CLzCm++ZJhChRANCAATS31XoNML0HlJBQjQC3IX4oM7kLbJk
        d+0eHfjmDIGq4FrtbOw0jIMqtGwJnc6k2uBCdh+KE8Uy8X+xOuEAXz3L
        -----END PRIVATE KEY-----
        """;
}

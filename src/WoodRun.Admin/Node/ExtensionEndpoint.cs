using Microsoft.AspNetCore.Http;

namespace WoodRun.Admin.Node;

public sealed record ExtensionEndpoint(string Method, string Path, RequestDelegate Handler, bool OnAdmin, bool OnStatus);

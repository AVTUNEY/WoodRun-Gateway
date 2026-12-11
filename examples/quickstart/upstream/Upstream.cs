#:sdk Microsoft.NET.Sdk.Web
#:property PublishAot=false

var app = WebApplication.CreateSlimBuilder(args).Build();
app.MapGet("/hello.txt", () => "Hello from behind WoodRun.\n");
await app.RunAsync("http://127.0.0.1:18081");

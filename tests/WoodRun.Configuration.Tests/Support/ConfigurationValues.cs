namespace WoodRun.Configuration.Tests.Support;

internal static class ConfigurationValues
{
    extension(WoodRunConfiguration configuration)
    {
        public string? Text(string key) => configuration.Values.GetValueOrDefault(key) is StringValue text ? text.Value : null;

        public double? Number(string key) => configuration.Values.GetValueOrDefault(key) is NumberValue number ? number.Value : null;

        public bool? Flag(string key) => configuration.Values.GetValueOrDefault(key) is BooleanValue flag ? flag.Value : null;

        public string[] List(string key) => configuration.Values.GetValueOrDefault(key) is ListValue list ? [.. list.Items] : [];

        public bool HasDirective(string group, string name, string value) =>
            configuration.NginxDirectives.TryGetValue(group, out var directives)
            && directives.Any(directive => directive.Name == name && directive.Value == value);
    }
}

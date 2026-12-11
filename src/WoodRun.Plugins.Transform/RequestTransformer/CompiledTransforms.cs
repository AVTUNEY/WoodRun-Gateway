using WoodRun.Pdk.Templates;

namespace WoodRun.Plugins.Transform.RequestTransformer;

internal sealed class CompiledTransforms(RequestTransformerConfig config)
{
    public IReadOnlyList<TransformEntry> RemoveHeaders { get; } = TransformEntry.Compile(config.Remove.Headers);

    public IReadOnlyList<TransformEntry> RenameHeaders { get; } = TransformEntry.Compile(config.Rename.Headers);

    public IReadOnlyList<TransformEntry> ReplaceHeaders { get; } = TransformEntry.Compile(config.Replace.Headers);

    public IReadOnlyList<TransformEntry> AddHeaders { get; } = TransformEntry.Compile(config.Add.Headers);

    public IReadOnlyList<TransformEntry> AppendHeaders { get; } = TransformEntry.Compile(config.Append.Headers);

    public IReadOnlyList<TransformEntry> RemoveQuery { get; } = TransformEntry.Compile(config.Remove.Querystring);

    public IReadOnlyList<TransformEntry> RenameQuery { get; } = TransformEntry.Compile(config.Rename.Querystring);

    public IReadOnlyList<TransformEntry> ReplaceQuery { get; } = TransformEntry.Compile(config.Replace.Querystring);

    public IReadOnlyList<TransformEntry> AddQuery { get; } = TransformEntry.Compile(config.Add.Querystring);

    public IReadOnlyList<TransformEntry> AppendQuery { get; } = TransformEntry.Compile(config.Append.Querystring);

    public IReadOnlyList<TransformEntry> RemoveBody { get; } = TransformEntry.Compile(config.Remove.Body);

    public IReadOnlyList<TransformEntry> RenameBody { get; } = TransformEntry.Compile(config.Rename.Body);

    public IReadOnlyList<TransformEntry> ReplaceBody { get; } = TransformEntry.Compile(config.Replace.Body);

    public IReadOnlyList<TransformEntry> AddBody { get; } = TransformEntry.Compile(config.Add.Body);

    public IReadOnlyList<TransformEntry> AppendBody { get; } = TransformEntry.Compile(config.Append.Body);

    public LuaTemplate? Uri { get; } = config.Replace.Uri is { Length: > 0 } uri ? LuaTemplate.Compile(uri) : null;

    public bool HasQuery => RemoveQuery.Count + RenameQuery.Count + ReplaceQuery.Count + AddQuery.Count + AppendQuery.Count > 0;

    public bool HasBody => RemoveBody.Count + RenameBody.Count + ReplaceBody.Count + AddBody.Count + AppendBody.Count > 0;
}

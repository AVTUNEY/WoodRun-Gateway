namespace WoodRun.Declarative.Tests;

internal static class SkipReasons
{
    public const string PluginSchemas = "needs the bundled plugin config schemas (Phase 3)";
    public const string PluginEntities = "needs plugin-defined entities such as credentials (Phase 3)";
    public const string CustomPluginDaos = "needs custom plugin DAO loading (Phase 3)";
    public const string LmdbKeys = "LMDB storage keys are not used: the immutable snapshot replaces LMDB (ADR-4)";
    public const string MetaschemaPending = "pending in the reference spec as well";
}

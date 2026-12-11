namespace WoodRun.Schema.Typedefs.Crypto;

[Flags]
internal enum KeyKinds
{
    None = 0,
    Public = 1,
    Private = 2,
    Any = Public | Private,
}

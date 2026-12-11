namespace WoodRun.Plugins.Auth.LdapAuth;

internal readonly record struct Asn1Header(int Tag, int Class, int Length, int ContentOffset, int HeaderLength, bool Constructed);

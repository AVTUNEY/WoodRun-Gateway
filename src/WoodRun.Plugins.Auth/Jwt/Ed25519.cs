using System.Numerics;
using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.Jwt;

internal static class Ed25519
{
    private const int KeyLength = 32;

    private static readonly BigInteger _p = BigInteger.Pow(2, 255) - 19;
    private static readonly BigInteger _d = Mod(-121665 * Inverse(121666));
    private static readonly BigInteger _l = BigInteger.Pow(2, 252) + BigInteger.Parse("27742317777372353535851937790883648493", System.Globalization.CultureInfo.InvariantCulture);
    private static readonly BigInteger _sqrtMinusOne = BigInteger.ModPow(2, (_p - 1) / 4, _p);
    private static readonly EdPoint _base = Decode(Convert.FromHexString("5866666666666666666666666666666666666666666666666666666666666666"))!.Value;

    public static bool Verify(byte[] publicKey, ReadOnlySpan<byte> message, byte[] signature)
    {
        if (publicKey.Length != KeyLength || signature.Length != 2 * KeyLength)
        {
            return false;
        }

        var s = Scalar(signature.AsSpan(KeyLength));
        if (s >= _l || Decode(publicKey) is not { } a || Decode(signature.AsSpan(0, KeyLength)) is not { } r)
        {
            return false;
        }

        var hash = SHA512.HashData([.. signature.AsSpan(0, KeyLength), .. publicKey, .. message]);
        var k = Scalar(hash) % _l;
        return Equal(Multiply(_base, s), Add(r, Multiply(a, k)));
    }

    private static EdPoint? Decode(ReadOnlySpan<byte> encoded)
    {
        var bytes = encoded.ToArray();
        var sign = bytes[31] >> 7;
        bytes[31] &= 0x7F;
        var y = Scalar(bytes);
        if (y >= _p)
        {
            return null;
        }

        var u = Mod((y * y) - 1);
        var v = Mod((_d * y * y) + 1);
        var x = Mod(u * BigInteger.ModPow(v, 3, _p) * BigInteger.ModPow(u * BigInteger.ModPow(v, 7, _p), (_p - 5) / 8, _p));
        var check = Mod(v * x * x);
        if (check != u)
        {
            if (check != Mod(-u))
            {
                return null;
            }

            x = Mod(x * _sqrtMinusOne);
        }

        if (x.IsZero && sign == 1)
        {
            return null;
        }

        if ((int)(x % 2) != sign)
        {
            x = _p - x;
        }

        return new EdPoint(x, y, BigInteger.One, Mod(x * y));
    }

    private static EdPoint Add(EdPoint first, EdPoint second)
    {
        var a = Mod((first.Y - first.X) * (second.Y - second.X));
        var b = Mod((first.Y + first.X) * (second.Y + second.X));
        var c = Mod(first.T * 2 * _d * second.T);
        var d = Mod(first.Z * 2 * second.Z);
        var (e, f, g, h) = (Mod(b - a), Mod(d - c), Mod(d + c), Mod(b + a));
        return new EdPoint(Mod(e * f), Mod(g * h), Mod(f * g), Mod(e * h));
    }

    private static EdPoint Multiply(EdPoint point, BigInteger scalar)
    {
        var result = new EdPoint(BigInteger.Zero, BigInteger.One, BigInteger.One, BigInteger.Zero);
        var addend = point;
        while (scalar > 0)
        {
            if (!scalar.IsEven)
            {
                result = Add(result, addend);
            }

            addend = Add(addend, addend);
            scalar >>= 1;
        }

        return result;
    }

    private static bool Equal(EdPoint first, EdPoint second) =>
        Mod(first.X * second.Z) == Mod(second.X * first.Z) && Mod(first.Y * second.Z) == Mod(second.Y * first.Z);

    private static BigInteger Scalar(ReadOnlySpan<byte> littleEndian) => new(littleEndian, isUnsigned: true, isBigEndian: false);

    private static BigInteger Inverse(BigInteger value) => BigInteger.ModPow(Mod(value), _p - 2, _p);

    private static BigInteger Mod(BigInteger value)
    {
        var result = value % _p;
        return result.Sign < 0 ? result + _p : result;
    }

    private readonly record struct EdPoint(BigInteger X, BigInteger Y, BigInteger Z, BigInteger T);
}

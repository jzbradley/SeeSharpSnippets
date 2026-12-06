using System.Buffers;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

public readonly struct Hash4<TAlg> :
    IUnsignedHash<Hash4<TAlg>, TAlg, UInt32>,
    ISignedHash<Hash4<TAlg>, TAlg, Int32>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly UInt32 _value;

    public static int ByteLength => 4;
    private Hash4(UInt32 value) => _value = value;

    public static Hash4<TAlg> From(UInt32 value) => new(value);
    public static Hash4<TAlg> From(Int32 value) => new(unchecked((UInt32)value));
    public UInt32 ToUnsigned() => _value;
    public Int32 ToSigned() => unchecked((Int32)_value);

    // Endian-explicit byte I/O
    public static Hash4<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt32BigEndian(source));
    public static Hash4<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt32LittleEndian(source));
    public bool TryWriteBigEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt32BigEndian(destination, _value);
    public bool TryWriteLittleEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt32LittleEndian(destination, _value);

    // Bitwise & equality
    public static Hash4<TAlg> operator &(Hash4<TAlg> l, Hash4<TAlg> r) => new(l._value & r._value);
    public static Hash4<TAlg> operator |(Hash4<TAlg> l, Hash4<TAlg> r) => new(l._value | r._value);
    public static Hash4<TAlg> operator ^(Hash4<TAlg> l, Hash4<TAlg> r) => new(l._value ^ r._value);
    public static Hash4<TAlg> operator ~(Hash4<TAlg> v) => new(~v._value);
    public static bool operator ==(Hash4<TAlg> l, Hash4<TAlg> r) => l._value == r._value;
    public static bool operator !=(Hash4<TAlg> l, Hash4<TAlg> r) => l._value != r._value;

    public bool Equals(Hash4<TAlg> other) => _value == other._value;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash4<TAlg> o && Equals(o);
    public override int GetHashCode() => unchecked((int)_value);

    // Formatting & parsing (forwarded to HashCodec)
    public override string ToString() => HashCodec.ToHexString<Hash4<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash4<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash4<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash4<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash4<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash4<TAlg>, TAlg>(s);
    public static Hash4<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash4<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash4<TAlg> result) => HashCodec.TryParse<Hash4<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash4<TAlg> result) => HashCodec.TryParse<Hash4<TAlg>, TAlg>(s.AsSpan(), out result);
}

public readonly struct Hash8<TAlg> :
    IUnsignedHash<Hash8<TAlg>, TAlg, UInt64>,
    ISignedHash<Hash8<TAlg>, TAlg, Int64>,
    IPartableHash<Hash8<TAlg>, TAlg, Hash4<SliceOf<TAlg>>>,
    IJoinableHash<Hash8<TAlg>, TAlg, Hash4<SliceOf<TAlg>>>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly UInt64 _value;

    public static int ByteLength => 8;
    private Hash8(UInt64 value) => _value = value;

    public static Hash8<TAlg> From(UInt64 value) => new(value);
    public static Hash8<TAlg> From(Int64 value) => new(unchecked((UInt64)value));
    public UInt64 ToUnsigned() => _value;
    public Int64 ToSigned() => unchecked((Int64)_value);

    public void Split(out Hash4<SliceOf<TAlg>> lower, out Hash4<SliceOf<TAlg>> upper)
    {
        lower = Hash4<SliceOf<TAlg>>.From(unchecked((uint)_value));
        upper = Hash4<SliceOf<TAlg>>.From(unchecked((uint)(_value >> 32)));
    }

    public static Hash8<TAlg> Join(Hash4<SliceOf<TAlg>> lower, Hash4<SliceOf<TAlg>> upper) =>
        new(((UInt64)upper.ToUnsigned() << 32) | lower.ToUnsigned());

    // Endian-explicit byte I/O
    public static Hash8<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt64BigEndian(source));
    public static Hash8<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt64LittleEndian(source));
    public bool TryWriteBigEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt64BigEndian(destination, _value);
    public bool TryWriteLittleEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt64LittleEndian(destination, _value);

    // Bitwise & equality
    public static Hash8<TAlg> operator &(Hash8<TAlg> l, Hash8<TAlg> r) => new(l._value & r._value);
    public static Hash8<TAlg> operator |(Hash8<TAlg> l, Hash8<TAlg> r) => new(l._value | r._value);
    public static Hash8<TAlg> operator ^(Hash8<TAlg> l, Hash8<TAlg> r) => new(l._value ^ r._value);
    public static Hash8<TAlg> operator ~(Hash8<TAlg> v) => new(~v._value);
    public static bool operator ==(Hash8<TAlg> l, Hash8<TAlg> r) => l._value == r._value;
    public static bool operator !=(Hash8<TAlg> l, Hash8<TAlg> r) => l._value != r._value;

    public bool Equals(Hash8<TAlg> other) => _value == other._value;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash8<TAlg> o && Equals(o);
    public override int GetHashCode() => unchecked((int)_value);

    // Formatting & parsing (forwarded to HashCodec)
    public override string ToString() => HashCodec.ToHexString<Hash8<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash8<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash8<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash8<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash8<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash8<TAlg>, TAlg>(s);
    public static Hash8<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash8<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash8<TAlg> result) => HashCodec.TryParse<Hash8<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash8<TAlg> result) => HashCodec.TryParse<Hash8<TAlg>, TAlg>(s.AsSpan(), out result);
}

public readonly struct Hash16<TAlg> :
    IUnsignedHash<Hash16<TAlg>, TAlg, UInt128>,
    ISignedHash<Hash16<TAlg>, TAlg, Int128>,
    IPartableHash<Hash16<TAlg>, TAlg, Hash8<SliceOf<TAlg>>>,
    IJoinableHash<Hash16<TAlg>, TAlg, Hash8<SliceOf<TAlg>>>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly UInt128 _value;

    public static int ByteLength => 16;
    private Hash16(UInt128 value) => _value = value;

    public static Hash16<TAlg> From(UInt128 value) => new(value);
    public static Hash16<TAlg> From(Int128 value) => new(unchecked((UInt128)value));
    public UInt128 ToUnsigned() => _value;
    public Int128 ToSigned() => unchecked((Int128)_value);

    public void Split(out Hash8<SliceOf<TAlg>> lower, out Hash8<SliceOf<TAlg>> upper)
    {
        lower = Hash8<SliceOf<TAlg>>.From(unchecked((uint)_value));
        upper = Hash8<SliceOf<TAlg>>.From(unchecked((uint)(_value >> 64)));
    }

    public static Hash16<TAlg> Join(Hash8<SliceOf<TAlg>> lower, Hash8<SliceOf<TAlg>> upper) =>
        new(((UInt128)upper.ToUnsigned() << 64) | lower.ToUnsigned());

    // Endian-explicit byte I/O
    public static Hash16<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt128BigEndian(source));
    public static Hash16<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt128LittleEndian(source));
    public bool TryWriteBigEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt128BigEndian(destination, _value);
    public bool TryWriteLittleEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt128LittleEndian(destination, _value);

    // Bitwise & equality
    public static Hash16<TAlg> operator &(Hash16<TAlg> l, Hash16<TAlg> r) => new(l._value & r._value);
    public static Hash16<TAlg> operator |(Hash16<TAlg> l, Hash16<TAlg> r) => new(l._value | r._value);
    public static Hash16<TAlg> operator ^(Hash16<TAlg> l, Hash16<TAlg> r) => new(l._value ^ r._value);
    public static Hash16<TAlg> operator ~(Hash16<TAlg> v) => new(~v._value);
    public static bool operator ==(Hash16<TAlg> l, Hash16<TAlg> r) => l._value == r._value;
    public static bool operator !=(Hash16<TAlg> l, Hash16<TAlg> r) => l._value != r._value;

    public bool Equals(Hash16<TAlg> other) => _value == other._value;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash16<TAlg> o && Equals(o);
    public override int GetHashCode() => unchecked((int)_value);

    // Formatting & parsing (forwarded to HashCodec)
    public override string ToString() => HashCodec.ToHexString<Hash16<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash16<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash16<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash16<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash16<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash16<TAlg>, TAlg>(s);
    public static Hash16<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash16<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash16<TAlg> result) => HashCodec.TryParse<Hash16<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash16<TAlg> result) => HashCodec.TryParse<Hash16<TAlg>, TAlg>(s.AsSpan(), out result);
}

public readonly struct Hash32<TAlg> :
    IPartableHash<Hash32<TAlg>, TAlg, Hash16<SliceOf<TAlg>>>,
    IJoinableHash<Hash32<TAlg>, TAlg, Hash16<SliceOf<TAlg>>>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly Hash16<SliceOf<TAlg>> _lower;
    private readonly Hash16<SliceOf<TAlg>> _upper;

    public static int ByteLength => 32;

    private Hash32(Hash16<SliceOf<TAlg>> lower, Hash16<SliceOf<TAlg>> upper)
    {
        _lower = lower;
        _upper = upper;
    }

    public void Split(out Hash16<SliceOf<TAlg>> lower, out Hash16<SliceOf<TAlg>> upper)
    {
        lower = _lower;
        upper = _upper;
    }

    public static Hash32<TAlg> Join(Hash16<SliceOf<TAlg>> lower, Hash16<SliceOf<TAlg>> upper) =>
        new(lower, upper);

    // Endian-explicit byte I/O (upper half first for big-endian, lower half first for little-endian)
    public static Hash32<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash16<SliceOf<TAlg>>.ReadBigEndian(source.Slice(16, 16)),
            upper: Hash16<SliceOf<TAlg>>.ReadBigEndian(source.Slice(0, 16)));

    public static Hash32<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash16<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(0, 16)),
            upper: Hash16<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(16, 16)));

    public bool TryWriteBigEndian(Span<byte> destination) =>
        destination.Length >= 32
        && _upper.TryWriteBigEndian(destination.Slice(0, 16))
        && _lower.TryWriteBigEndian(destination.Slice(16, 16));

    public bool TryWriteLittleEndian(Span<byte> destination) =>
        destination.Length >= 32
        && _lower.TryWriteLittleEndian(destination.Slice(0, 16))
        && _upper.TryWriteLittleEndian(destination.Slice(16, 16));

    // Bitwise & equality
    public static Hash32<TAlg> operator &(Hash32<TAlg> l, Hash32<TAlg> r) => new(l._lower & r._lower, l._upper & r._upper);
    public static Hash32<TAlg> operator |(Hash32<TAlg> l, Hash32<TAlg> r) => new(l._lower | r._lower, l._upper | r._upper);
    public static Hash32<TAlg> operator ^(Hash32<TAlg> l, Hash32<TAlg> r) => new(l._lower ^ r._lower, l._upper ^ r._upper);
    public static Hash32<TAlg> operator ~(Hash32<TAlg> v) => new(~v._lower, ~v._upper);
    public static bool operator ==(Hash32<TAlg> l, Hash32<TAlg> r) => l._lower == r._lower && l._upper == r._upper;
    public static bool operator !=(Hash32<TAlg> l, Hash32<TAlg> r) => !(l == r);

    public bool Equals(Hash32<TAlg> other) => this == other;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash32<TAlg> o && Equals(o);
    public override int GetHashCode() => _lower.GetHashCode();

    // Formatting & parsing (identical forwarding block)
    public override string ToString() => HashCodec.ToHexString<Hash32<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash32<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash32<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash32<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash32<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash32<TAlg>, TAlg>(s);
    public static Hash32<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash32<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash32<TAlg> result) => HashCodec.TryParse<Hash32<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash32<TAlg> result) => HashCodec.TryParse<Hash32<TAlg>, TAlg>(s.AsSpan(), out result);
}

public readonly struct Hash64<TAlg> :
    IPartableHash<Hash64<TAlg>, TAlg, Hash32<SliceOf<TAlg>>>,
    IJoinableHash<Hash64<TAlg>, TAlg, Hash32<SliceOf<TAlg>>>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly Hash32<SliceOf<TAlg>> _lower;
    private readonly Hash32<SliceOf<TAlg>> _upper;

    public static int ByteLength => 64;

    private Hash64(Hash32<SliceOf<TAlg>> lower, Hash32<SliceOf<TAlg>> upper)
    {
        _lower = lower;
        _upper = upper;
    }

    public void Split(out Hash32<SliceOf<TAlg>> lower, out Hash32<SliceOf<TAlg>> upper)
    {
        lower = _lower;
        upper = _upper;
    }

    public static Hash64<TAlg> Join(Hash32<SliceOf<TAlg>> lower, Hash32<SliceOf<TAlg>> upper) =>
        new(lower, upper);

    // Endian-explicit byte I/O (upper half first for big-endian, lower half first for little-endian)
    public static Hash64<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash32<SliceOf<TAlg>>.ReadBigEndian(source.Slice(32, 32)),
            upper: Hash32<SliceOf<TAlg>>.ReadBigEndian(source.Slice(0, 32)));

    public static Hash64<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash32<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(0, 32)),
            upper: Hash32<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(32, 32)));

    public bool TryWriteBigEndian(Span<byte> destination) =>
        destination.Length >= 64
        && _upper.TryWriteBigEndian(destination.Slice(0, 32))
        && _lower.TryWriteBigEndian(destination.Slice(32, 32));

    public bool TryWriteLittleEndian(Span<byte> destination) =>
        destination.Length >= 64
        && _lower.TryWriteLittleEndian(destination.Slice(0, 32))
        && _upper.TryWriteLittleEndian(destination.Slice(32, 32));

    // Bitwise & equality
    public static Hash64<TAlg> operator &(Hash64<TAlg> l, Hash64<TAlg> r) => new(l._lower & r._lower, l._upper & r._upper);
    public static Hash64<TAlg> operator |(Hash64<TAlg> l, Hash64<TAlg> r) => new(l._lower | r._lower, l._upper | r._upper);
    public static Hash64<TAlg> operator ^(Hash64<TAlg> l, Hash64<TAlg> r) => new(l._lower ^ r._lower, l._upper ^ r._upper);
    public static Hash64<TAlg> operator ~(Hash64<TAlg> v) => new(~v._lower, ~v._upper);
    public static bool operator ==(Hash64<TAlg> l, Hash64<TAlg> r) => l._lower == r._lower && l._upper == r._upper;
    public static bool operator !=(Hash64<TAlg> l, Hash64<TAlg> r) => !(l == r);

    public bool Equals(Hash64<TAlg> other) => this == other;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash64<TAlg> o && Equals(o);
    public override int GetHashCode() => _lower.GetHashCode();

    // Formatting & parsing (identical forwarding block)
    public override string ToString() => HashCodec.ToHexString<Hash64<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash64<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash64<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash64<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash64<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash64<TAlg>, TAlg>(s);
    public static Hash64<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash64<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash64<TAlg> result) => HashCodec.TryParse<Hash64<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash64<TAlg> result) => HashCodec.TryParse<Hash64<TAlg>, TAlg>(s.AsSpan(), out result);
}


public interface IHashAlgorithm;
public interface ICryptographicAlgorithm : IHashAlgorithm;
public interface INonCryptographicAlgorithm : IHashAlgorithm;

public readonly struct Untyped : INonCryptographicAlgorithm;
public readonly struct SliceOf<TAlg> : INonCryptographicAlgorithm
    where TAlg : unmanaged, IHashAlgorithm;

public interface IHash<TSelf, TAlg> :
    IEquatable<TSelf>,
    IEqualityOperators<TSelf, TSelf, bool>,
    IBitwiseOperators<TSelf, TSelf, TSelf>,
    ISpanFormattable,
    IUtf8SpanFormattable,
    ISpanParsable<TSelf>
    where TSelf : unmanaged, IHash<TSelf, TAlg>
    where TAlg : unmanaged, IHashAlgorithm
{
  static abstract int ByteLength { get; }
  static abstract TSelf ReadBigEndian(ReadOnlySpan<byte> source);
  static abstract TSelf ReadLittleEndian(ReadOnlySpan<byte> source);
  bool TryWriteBigEndian(Span<byte> destination);
  bool TryWriteLittleEndian(Span<byte> destination);
}

public interface IUnsignedHash<TSelf, TAlg, TUnsigned> : IHash<TSelf, TAlg>
    where TSelf : unmanaged, IUnsignedHash<TSelf, TAlg, TUnsigned>
    where TAlg : unmanaged, IHashAlgorithm
    where TUnsigned : IUnsignedNumber<TUnsigned>
{
  static abstract TSelf From(TUnsigned value);
  TUnsigned ToUnsigned();
}

public interface ISignedHash<TSelf, TAlg, TSigned> : IHash<TSelf, TAlg>
    where TSelf : unmanaged, ISignedHash<TSelf, TAlg, TSigned>
    where TAlg : unmanaged, IHashAlgorithm
    where TSigned : ISignedNumber<TSigned>
{
  static abstract TSelf From(TSigned value);
  TSigned ToSigned();
}

public interface IPartableHash<TSelf, TAlg, TPart> : IHash<TSelf, TAlg>
    where TSelf : unmanaged, IPartableHash<TSelf, TAlg, TPart>
    where TAlg : unmanaged, IHashAlgorithm
    where TPart : unmanaged, IHash<TPart, SliceOf<TAlg>>
{
  void Split(out TPart lower, out TPart upper);
}

public interface IJoinableHash<TSelf, TAlg, TPart> : IHash<TSelf, TAlg>
    where TSelf : unmanaged, IJoinableHash<TSelf, TAlg, TPart>
    where TAlg : unmanaged, IHashAlgorithm
    where TPart : unmanaged, IHash<TPart, SliceOf<TAlg>>
{
  static abstract TSelf Join(TPart lower, TPart upper);
}

public static class HashExtensions
{
  /// <summary>Constant-time equality for any hash type.</summary>
  public static bool FixedTimeEquals<THash, TAlg>(this THash left, THash right)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm =>
      CryptographicOperations.FixedTimeEquals(
          MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in left, 1)),
          MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in right, 1)));

  /// <summary>Compile-time gated constant-time check for cryptographic digests only.</summary>
  public static bool VerifyCryptographic<THash, TAlg>(this THash left, THash right)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, ICryptographicAlgorithm =>
      left.FixedTimeEquals<THash, TAlg>(right);
}

internal static class HashCodec
{
  private static ReadOnlySpan<byte> LowerHex => "0123456789abcdef"u8;
  private static ReadOnlySpan<byte> UpperHex => "0123456789ABCDEF"u8;

  public static bool TryFormatChars<THash, TAlg>(
      in THash hash, Span<char> destination, out int charsWritten, ReadOnlySpan<char> format)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm
  {
    int byteLen = THash.ByteLength;
    if (destination.Length < byteLen * 2)
    {
      charsWritten = 0;
      return false;
    }
    
    Span<byte> bytes = stackalloc byte[byteLen];
    hash.TryWriteBigEndian(bytes);

    bool upper = format.Length == 1 && format[0] == 'X';
    ReadOnlySpan<byte> table = upper ? UpperHex : LowerHex;
    for (int i = 0; i < byteLen; i++)
    {
      byte b = bytes[i];
      destination[i * 2] = (char)table[b >> 4];
      destination[i * 2 + 1] = (char)table[b & 0xF];
    }

    charsWritten = byteLen * 2;
    return true;
  }

  public static bool TryFormatUtf8<THash, TAlg>(
      in THash hash, Span<byte> destination, out int bytesWritten, ReadOnlySpan<char> format)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm
  {
    int byteLen = THash.ByteLength;
    if (destination.Length < byteLen * 2)
    {
      bytesWritten = 0;
      return false;
    }

    Span<byte> bytes = stackalloc byte[byteLen];
    hash.TryWriteBigEndian(bytes);

    bool upper = format.Length == 1 && format[0] == 'X';
    ReadOnlySpan<byte> table = upper ? UpperHex : LowerHex;
    for (int i = 0; i < byteLen; i++)
    {
      byte b = bytes[i];
      destination[i * 2] = table[b >> 4];
      destination[i * 2 + 1] = table[b & 0xF];
    }

    bytesWritten = byteLen * 2;
    return true;
  }

  public static string ToHexString<THash, TAlg>(in THash hash, string? format)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm
  {
    Span<char> chars = stackalloc char[THash.ByteLength * 2];
    TryFormatChars<THash, TAlg>(in hash, chars, out _, format.AsSpan());
    return new string(chars);
  }

  public static bool TryParse<THash, TAlg>(ReadOnlySpan<char> s, out THash result)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm
  {
    int byteLen = THash.ByteLength;
    if (s.Length != byteLen * 2)
    {
      result = default;
      return false;
    }

    Span<byte> bytes = stackalloc byte[byteLen];
    if (Convert.FromHexString(s, bytes, out _, out int written) != OperationStatus.Done || written != byteLen)
    {
      result = default;
      return false;
    }

    result = THash.ReadBigEndian(bytes);
    return true;
  }

  public static THash Parse<THash, TAlg>(ReadOnlySpan<char> s)
      where THash : unmanaged, IHash<THash, TAlg>
      where TAlg : unmanaged, IHashAlgorithm =>
      TryParse<THash, TAlg>(s, out var result)
          ? result
          : throw new FormatException($"Expected {THash.ByteLength * 2} hex characters for {typeof(THash).Name}.");
}

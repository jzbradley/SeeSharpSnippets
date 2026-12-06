function primitiveHashClass(byteLength, partable=false) {
  const halfLength=byteLength>>1;
  const halfBits=byteLength*4;
  const wholeBits=byteLength*8;

  const partableInterfaces=partable?`,
    IPartableHash<Hash${byteLength}<TAlg>, TAlg, Hash${halfLength}<SliceOf<TAlg>>>,
    IJoinableHash<Hash${byteLength}<TAlg>, TAlg, Hash${halfLength}<SliceOf<TAlg>>>`:"";
  const partableMembers=partable?`

    public void Split(out Hash${halfLength}<SliceOf<TAlg>> lower, out Hash${halfLength}<SliceOf<TAlg>> upper)
    {
        lower = Hash${halfLength}<SliceOf<TAlg>>.From(unchecked((uint)_value));
        upper = Hash${halfLength}<SliceOf<TAlg>>.From(unchecked((uint)(_value >> ${halfBits})));
    }

    public static Hash${byteLength}<TAlg> Join(Hash${halfLength}<SliceOf<TAlg>> lower, Hash${halfLength}<SliceOf<TAlg>> upper) =>
        new(((UInt${wholeBits})upper.ToUnsigned() << ${halfBits}) | lower.ToUnsigned());`:"";
  return `public readonly struct Hash${byteLength}<TAlg> :
    IUnsignedHash<Hash${byteLength}<TAlg>, TAlg, UInt${wholeBits}>,
    ISignedHash<Hash${byteLength}<TAlg>, TAlg, Int${wholeBits}>${partableInterfaces}
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly UInt${wholeBits} _value;

    public static int ByteLength => ${byteLength};
    private Hash${byteLength}(UInt${wholeBits} value) => _value = value;

    public static Hash${byteLength}<TAlg> From(UInt${wholeBits} value) => new(value);
    public static Hash${byteLength}<TAlg> From(Int${wholeBits} value) => new(unchecked((UInt${wholeBits})value));
    public UInt${wholeBits} ToUnsigned() => _value;
    public Int${wholeBits} ToSigned() => unchecked((Int${wholeBits})_value);${partableMembers}

    // Endian-explicit byte I/O
    public static Hash${byteLength}<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt${wholeBits}BigEndian(source));
    public static Hash${byteLength}<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(BinaryPrimitives.ReadUInt${wholeBits}LittleEndian(source));
    public bool TryWriteBigEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt${wholeBits}BigEndian(destination, _value);
    public bool TryWriteLittleEndian(Span<byte> destination) =>
        BinaryPrimitives.TryWriteUInt${wholeBits}LittleEndian(destination, _value);

    // Bitwise & equality
    public static Hash${byteLength}<TAlg> operator &(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._value & r._value);
    public static Hash${byteLength}<TAlg> operator |(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._value | r._value);
    public static Hash${byteLength}<TAlg> operator ^(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._value ^ r._value);
    public static Hash${byteLength}<TAlg> operator ~(Hash${byteLength}<TAlg> v) => new(~v._value);
    public static bool operator ==(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => l._value == r._value;
    public static bool operator !=(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => l._value != r._value;

    public bool Equals(Hash${byteLength}<TAlg> other) => _value == other._value;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash${byteLength}<TAlg> o && Equals(o);
    public override int GetHashCode() => unchecked((int)_value);

    // Formatting & parsing (forwarded to HashCodec)
    public override string ToString() => HashCodec.ToHexString<Hash${byteLength}<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash${byteLength}<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash${byteLength}<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash${byteLength}<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash${byteLength}<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash${byteLength}<TAlg>, TAlg>(s);
    public static Hash${byteLength}<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash${byteLength}<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash${byteLength}<TAlg> result) => HashCodec.TryParse<Hash${byteLength}<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash${byteLength}<TAlg> result) => HashCodec.TryParse<Hash${byteLength}<TAlg>, TAlg>(s.AsSpan(), out result);
}`
}

function compositeHashClass(byteLength) {
  const halfLength = byteLength >> 1;

  return `public readonly struct Hash${byteLength}<TAlg> :
    IPartableHash<Hash${byteLength}<TAlg>, TAlg, Hash${halfLength}<SliceOf<TAlg>>>,
    IJoinableHash<Hash${byteLength}<TAlg>, TAlg, Hash${halfLength}<SliceOf<TAlg>>>
    where TAlg : unmanaged, IHashAlgorithm
{
    private readonly Hash${halfLength}<SliceOf<TAlg>> _lower;
    private readonly Hash${halfLength}<SliceOf<TAlg>> _upper;

    public static int ByteLength => ${byteLength};

    private Hash${byteLength}(Hash${halfLength}<SliceOf<TAlg>> lower, Hash${halfLength}<SliceOf<TAlg>> upper)
    {
        _lower = lower;
        _upper = upper;
    }

    public void Split(out Hash${halfLength}<SliceOf<TAlg>> lower, out Hash${halfLength}<SliceOf<TAlg>> upper)
    {
        lower = _lower;
        upper = _upper;
    }

    public static Hash${byteLength}<TAlg> Join(Hash${halfLength}<SliceOf<TAlg>> lower, Hash${halfLength}<SliceOf<TAlg>> upper) =>
        new(lower, upper);

    // Endian-explicit byte I/O (upper half first for big-endian, lower half first for little-endian)
    public static Hash${byteLength}<TAlg> ReadBigEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash${halfLength}<SliceOf<TAlg>>.ReadBigEndian(source.Slice(${halfLength}, ${halfLength})),
            upper: Hash${halfLength}<SliceOf<TAlg>>.ReadBigEndian(source.Slice(0, ${halfLength})));

    public static Hash${byteLength}<TAlg> ReadLittleEndian(ReadOnlySpan<byte> source) =>
        new(
            lower: Hash${halfLength}<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(0, ${halfLength})),
            upper: Hash${halfLength}<SliceOf<TAlg>>.ReadLittleEndian(source.Slice(${halfLength}, ${halfLength})));

    public bool TryWriteBigEndian(Span<byte> destination) =>
        destination.Length >= ${byteLength}
        && _upper.TryWriteBigEndian(destination.Slice(0, ${halfLength}))
        && _lower.TryWriteBigEndian(destination.Slice(${halfLength}, ${halfLength}));

    public bool TryWriteLittleEndian(Span<byte> destination) =>
        destination.Length >= ${byteLength}
        && _lower.TryWriteLittleEndian(destination.Slice(0, ${halfLength}))
        && _upper.TryWriteLittleEndian(destination.Slice(${halfLength}, ${halfLength}));

    // Bitwise & equality
    public static Hash${byteLength}<TAlg> operator &(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._lower & r._lower, l._upper & r._upper);
    public static Hash${byteLength}<TAlg> operator |(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._lower | r._lower, l._upper | r._upper);
    public static Hash${byteLength}<TAlg> operator ^(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => new(l._lower ^ r._lower, l._upper ^ r._upper);
    public static Hash${byteLength}<TAlg> operator ~(Hash${byteLength}<TAlg> v) => new(~v._lower, ~v._upper);
    public static bool operator ==(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => l._lower == r._lower && l._upper == r._upper;
    public static bool operator !=(Hash${byteLength}<TAlg> l, Hash${byteLength}<TAlg> r) => !(l == r);

    public bool Equals(Hash${byteLength}<TAlg> other) => this == other;
    public override bool Equals([NotNullWhen(true)] object? obj) => obj is Hash${byteLength}<TAlg> o && Equals(o);
    public override int GetHashCode() => _lower.GetHashCode();

    // Formatting & parsing (identical forwarding block)
    public override string ToString() => HashCodec.ToHexString<Hash${byteLength}<TAlg>, TAlg>(in this, null);
    public string ToString(string? format, IFormatProvider? provider) => HashCodec.ToHexString<Hash${byteLength}<TAlg>, TAlg>(in this, format);
    public bool TryFormat(Span<char> dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatChars<Hash${byteLength}<TAlg>, TAlg>(in this, dst, out written, format);
    public bool TryFormat(Span<byte> utf8Dst, out int written, ReadOnlySpan<char> format = default, IFormatProvider? provider = null) =>
        HashCodec.TryFormatUtf8<Hash${byteLength}<TAlg>, TAlg>(in this, utf8Dst, out written, format);

    public static Hash${byteLength}<TAlg> Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null) => HashCodec.Parse<Hash${byteLength}<TAlg>, TAlg>(s);
    public static Hash${byteLength}<TAlg> Parse(string s, IFormatProvider? provider = null) => HashCodec.Parse<Hash${byteLength}<TAlg>, TAlg>(s.AsSpan());
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Hash${byteLength}<TAlg> result) => HashCodec.TryParse<Hash${byteLength}<TAlg>, TAlg>(s, out result);
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Hash${byteLength}<TAlg> result) => HashCodec.TryParse<Hash${byteLength}<TAlg>, TAlg>(s.AsSpan(), out result);
}`
}

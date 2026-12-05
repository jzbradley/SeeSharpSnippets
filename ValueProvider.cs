// lazy/deferred evaluation for binding to inheriting and/or fallback sources via delegation
// _.GetValueFrom( ... ).Or( ... ).Or( ... ).Or( ... ) ...


using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

internal delegate bool ValueProvider<T>([MaybeNullWhen(false)] out T value);

internal static class ValueProvider
{
  public static ValueProvider<T> Empty<T>()
    => static ([MaybeNullWhen(false)] out value) => false.DefaultResult(out value);

  public static ValueProvider<T> Constant<T>(T constant)
    => ([MaybeNullWhen(false)] out value) => constant.TrueResult(out value);

  // Flat loop avoids nested delegate calls if chains grow dynamically
  public static ValueProvider<T> FirstOf<T>(params ReadOnlySpan<ValueProvider<T>> providers)
  {
    var copy = providers.ToImmutableArray();
    return ([MaybeNullWhen(false)] out value) =>
    {
      foreach (var provider in copy)
        if (provider(out value)) return true;
      return false.DefaultResult(out value);
    };
  }
}

internal static class ValueProviderExtensions
{
    public static ValueProvider<MemberProvider<TOwner, TValue>, TValue> GetValueFrom<TOwner, TValue>(
        this TOwner? owner,
        Func<TOwner, TValue> getValue,
        Func<TOwner, bool>? hasValue = null)
        where TOwner : class
      => new(new(owner, getValue, hasValue));
  
  public static ValueProvider<TValue> GetValueFrom<TSource, TValue>(
      this Func<TSource?> getSource,
      Func<TSource, TValue> getValue,
      Func<TSource, bool>? hasValue = null
    )
      where TSource : class
    => ([MaybeNullWhen(false)] out value) => getSource().GetValueFrom(getValue, hasValue).TryGetValue(out value);

  public static ValueProvider<TValue> GetWeakValueFrom<TSource, TValue>(
      this TSource source,
      Func<TSource, TValue> getValue,
      Func<TSource, bool>? hasValue = null
    )
      where TSource : class
  {
    var reference = new WeakReference<TSource>(source);
    return ([MaybeNullWhen(false)] out value)
         => reference.TryGetTarget(out var target) && (hasValue is null || hasValue(target))
            ? getValue(target).TrueResult(out value)
            : false.DefaultResult(out value);
  }

  public delegate bool TrySelector<in TSource, TValue>(
      TSource source,
      [MaybeNullWhen(false)] out TValue value);

  public static ValueProvider<TValue> GetValueFrom<TSource, TValue>(this TSource? source, TrySelector<TSource, TValue> tryGetValue)
      where TSource : class
    => ([MaybeNullWhen(false)] out value) => source is not null ? tryGetValue(source, out value) : false.DefaultResult(out value);

  public static ValueProvider<T> Or<T>(this ValueProvider<T> primary, ValueProvider<T> fallback)
    => ([MaybeNullWhen(false)] out value) => primary(out value) || fallback(out value);

  public static ValueProvider<T> Or<T>(this ValueProvider<T> primary, T fallback)
    => ([MaybeNullWhen(false)] out value) =>  primary(out value) || fallback.TrueResult(out value);

  public static ValueProvider<TResult> Select<T, TResult>(this ValueProvider<T> provider, Func<T, TResult> transform)
    => ([MaybeNullWhen(false)] out result)
       => provider(out var value)
          ? transform(value).TrueResult(out result)
          : false.DefaultResult(out result);

  public static T? GetValueOrDefault<T>(this ValueProvider<T> provider)
    => provider(out var value) ? value : default;
  
}

internal interface IValueProvider<TValue>
{
    bool TryGetValue([MaybeNullWhen(false)] out TValue value);
}

internal readonly struct ValueProvider<TProvider, TValue>(TProvider inner) : IValueProvider<TValue>
    where TProvider : struct, IValueProvider<TValue>
{
    internal readonly TProvider Inner = inner;

    public bool TryGetValue([MaybeNullWhen(false)] out TValue value) =>
        Inner.TryGetValue(out value);

    public TValue? GetValueOrDefault() =>
        Inner.TryGetValue(out var value) ? value : default;

    public ValueProvider<OrProvider<TProvider, TOther, TValue>, TValue> Or<TOther>(
        ValueProvider<TOther, TValue> fallback)
        where TOther : struct, IValueProvider<TValue> =>
        new(new(Inner, fallback.Inner));

    public ValueProvider<OrProvider<TProvider, ConstantProvider<TValue>, TValue>, TValue> Or(
        TValue fallback) =>
        new(new(Inner, new(fallback)));
}
internal interface IValueAccessor<in TOwner, TValue>
{
    static abstract bool TryGet(TOwner owner, [MaybeNullWhen(false)] out TValue value);
}

internal readonly struct MemberProvider<TOwner, TValue, TAccessor>(TOwner? owner)
    : IValueProvider<TValue>
    where TOwner : class
    where TAccessor : struct, IValueAccessor<TOwner, TValue>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        if (owner is not null)
            return TAccessor.TryGet(owner, out value);

        value = default;
        return false;
    }
}
internal readonly struct MemberProvider<TOwner, TValue>(
    TOwner? owner,
    Func<TOwner, TValue> getValue,
    Func<TOwner, bool>? hasValue) : IValueProvider<TValue>
    where TOwner : class
{
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        if (owner is null || (hasValue is not null && !hasValue(owner)))
        {
            value = default;
            return false;
        }

        value = getValue(owner);
        return true;
    }
}

internal readonly struct OrProvider<TFirst, TSecond, TValue>(
    TFirst first,
    TSecond second) : IValueProvider<TValue>
    where TFirst : struct, IValueProvider<TValue>
    where TSecond : struct, IValueProvider<TValue>
{
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value) =>
        first.TryGetValue(out value) || second.TryGetValue(out value);
}

internal readonly struct ConstantProvider<TValue>(TValue constant) : IValueProvider<TValue>
{
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        value = constant;
        return true;
    }
}
internal readonly struct ValueSource<TOwner>(TOwner? owner) where TOwner : class
{
    public ValueProvider<MemberProvider<TOwner, TValue, TAccessor>, TValue> Get<TValue, TAccessor>()
        where TAccessor : struct, IValueAccessor<TOwner, TValue> =>
        new(new(owner));
}

internal static class ValueSourceExtensions
{
    public static ValueSource<TOwner> From<TOwner>(this TOwner? owner) where TOwner : class =>
        new(owner);
}

file static class ResultExtensions
{
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool TrueResult<T>(this T @return, out T result)
  {
    result = @return; return true;
  }
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool FalseResult<T>(this T @return, out T result)
  {
    result = @return; return false;
  }
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public static bool DefaultResult<T>(this bool @return, [MaybeNullWhen(false)] out T result, T? @default = default)
  {
    result = @default;
    return @return;
  }
}

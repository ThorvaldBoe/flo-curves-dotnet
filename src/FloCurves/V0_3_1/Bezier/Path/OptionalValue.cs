namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Represents Rust's <c>Option&lt;T&gt;</c>, including for value-type items.</summary>
public readonly struct OptionalValue<T>
{
    private OptionalValue(T value) => (HasValue, Value) = (true, value);

    public bool HasValue { get; }
    public T Value { get; }

    public static OptionalValue<T> None => default;
    public static OptionalValue<T> Some(T value) => new(value);
}

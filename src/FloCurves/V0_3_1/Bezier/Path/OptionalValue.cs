namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>Represents Rust's <c>Option&lt;T&gt;</c>, including for value-type items.</summary>
public readonly record struct OptionalValue<T>(bool HasValue, T Value)
{
    public static OptionalValue<T> None => default;
    public static OptionalValue<T> Some(T value) => new(true, value);
}

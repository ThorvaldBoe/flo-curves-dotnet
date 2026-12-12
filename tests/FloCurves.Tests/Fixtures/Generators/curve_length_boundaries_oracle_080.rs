use flo_curves::bezier::{curve_length, BezierCurveFactory, Curve};
use flo_curves::Coord2;

fn bits(value: f64) -> String {
    format!("{:016X}", value.to_bits())
}

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        Coord2(1.0, 0.0),
    );
    let minimum_error = 1e-12_f64;
    let cases = [
        ("negative", -1.0),
        ("zero", 0.0),
        ("minimum_below", f64::from_bits(minimum_error.to_bits() - 1)),
        ("minimum", minimum_error),
        ("minimum_above", f64::from_bits(minimum_error.to_bits() + 1)),
        ("positive_infinity", f64::INFINITY),
    ];

    for (name, max_error) in cases {
        println!("{name},{},{}", bits(max_error), bits(curve_length(&curve, max_error)));
    }
}

use flo_curves::bezier::*;
use flo_curves::BezierCurveFactory;
use flo_curves::geo::Coord2;

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, -10.0)),
        Coord2(10.0, 0.0),
    );
    let min_error = 1.0e-12_f64;
    let cases = [
        ("below_min", f64::from_bits(min_error.to_bits() - 1)),
        ("at_min", min_error),
        ("above_min", f64::from_bits(min_error.to_bits() + 1)),
        ("zero", 0.0),
        ("negative", -0.5),
        ("negative_infinity", f64::NEG_INFINITY),
        ("positive_infinity", f64::INFINITY),
    ];
    for (name, error) in cases {
        println!("case,{name},{:.17}", curve_length(&curve, error));
    }
}

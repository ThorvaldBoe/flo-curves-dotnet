use flo_curves::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::Curve;

fn emit_curves(name: &str, path: &SimpleBezierPath) {
    for (index, curve) in path.to_curves::<Curve<Coord2>>().iter().enumerate() {
        let (control1, control2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{name},{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}

fn main() {
    let max = f64::MAX;
    let ulp = max - f64::from_bits(max.to_bits() - 1);
    let origin = Coord2(max - 8.0 * ulp, 0.0);
    let path = BezierPathBuilder::<SimpleBezierPath>::start(origin)
        .line_to(origin)
        .line_to(Coord2(origin.0 - ulp, 1.0e-16))
        .curve_to((Coord2(origin.0 - 2.0 * ulp, 2.0e-16),
                   Coord2(origin.0 - 4.0 * ulp, 4.0e-16)),
                  Coord2(origin.0 - 5.0 * ulp, 2.0e-16))
        .line_to(Coord2(origin.0 - 6.0 * ulp, 1.0e-16))
        .line_to(origin)
        .build();

    emit_curves("original", &path);
    emit_curves("reversed", &path.reversed::<SimpleBezierPath>());

    let exact: Bounds<Coord2> = path_bounding_box(&path);
    let fast: Bounds<Coord2> = path_fast_bounding_box(&path);
    println!("bounds,exact,{:.17e},{:.17e},{:.17e},{:.17e}",
        exact.min().0, exact.min().1, exact.max().0, exact.max().1);
    println!("bounds,fast,{:.17e},{:.17e},{:.17e},{:.17e}",
        fast.min().0, fast.min().1, fast.max().0, fast.max().1);
    println!("winding,{}", path.is_clockwise());
}

use flo_curves::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::Curve;

fn emit_curves(name: &str, path: &SimpleBezierPath) {
    for (index, curve) in path.to_curves::<Curve<Coord2>>().iter().enumerate() {
        let (control1, control2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}

fn main() {
    let origin = Coord2(1_000_000_000_000_000.0, -1_000_000_000_000_000.0);
    let next_x = origin.0 + 0.125;
    let path = BezierPathBuilder::<SimpleBezierPath>::start(origin)
        .line_to(origin)
        .line_to(Coord2(next_x, origin.1))
        .curve_to((Coord2(origin.0 - 2.0, origin.1 + 8.0),
                   Coord2(origin.0 + 8.0, origin.1 + 10.0)),
                  Coord2(origin.0 + 6.0, origin.1 + 4.0))
        .line_to(Coord2(origin.0 + 6.0, origin.1))
        .line_to(origin)
        .build();

    emit_curves("original", &path);
    let reversed = path.reversed::<SimpleBezierPath>();
    emit_curves("reversed", &reversed);

    let exact: Bounds<Coord2> = path_bounding_box(&path);
    let fast: Bounds<Coord2> = path_fast_bounding_box(&path);
    println!("bounds,exact,{:.17},{:.17},{:.17},{:.17}",
        exact.min().0, exact.min().1, exact.max().0, exact.max().1);
    println!("bounds,fast,{:.17},{:.17},{:.17},{:.17}",
        fast.min().0, fast.min().1, fast.max().0, fast.max().1);
    println!("winding,{}", path.is_clockwise());
}

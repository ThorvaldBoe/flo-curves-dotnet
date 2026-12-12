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
    let origin = Coord2(0.0, 0.0);
    let tiny = 1.0e-200;
    let x_scale = 1.0e150;
    let y_scale = 1.0e-150;
    let path = BezierPathBuilder::<SimpleBezierPath>::start(origin)
        .line_to(Coord2(tiny, 0.0))
        .curve_to((Coord2(tiny, y_scale), Coord2(x_scale, 2.0 * y_scale)),
                  Coord2(x_scale, y_scale))
        .line_to(Coord2(x_scale, 0.0))
        .line_to(origin)
        .build();

    emit_curves("original", &path);
    let reversed = path.reversed::<SimpleBezierPath>();
    emit_curves("reversed", &reversed);

    let exact: Bounds<Coord2> = path_bounding_box(&path);
    let fast: Bounds<Coord2> = path_fast_bounding_box(&path);
    println!("bounds,exact,{:.17e},{:.17e},{:.17e},{:.17e}",
        exact.min().0, exact.min().1, exact.max().0, exact.max().1);
    println!("bounds,fast,{:.17e},{:.17e},{:.17e},{:.17e}",
        fast.min().0, fast.min().1, fast.max().0, fast.max().1);
    println!("winding,{}", path.is_clockwise());
}

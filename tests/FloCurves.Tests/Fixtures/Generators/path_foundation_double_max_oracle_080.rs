use flo_curves::bezier::path::*;
use flo_curves::bezier::Curve;
use flo_curves::*;

fn emit_case(name: &str, path: &SimpleBezierPath) {
    for (index, curve) in path.to_curves::<Curve<Coord2>>().iter().enumerate() {
        let (control1, control2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{name}_original,{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
    for (index, curve) in path.reversed::<SimpleBezierPath>().to_curves::<Curve<Coord2>>().iter().enumerate() {
        let (control1, control2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{name}_reversed,{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }

    let exact: Bounds<Coord2> = path_bounding_box(path);
    let fast: Bounds<Coord2> = path_fast_bounding_box(path);
    for (label, bounds) in [("exact", exact), ("fast", fast)] {
        println!("bounds,{name},{label},{:.17e},{:.17e},{:.17e},{:.17e}",
            bounds.min().0, bounds.min().1, bounds.max().0, bounds.max().1);
    }
    println!("winding,{name},{}", path.is_clockwise());
}

fn adjacent_path(origin_x: f64, step: f64) -> SimpleBezierPath {
    let origin = Coord2(origin_x, 0.0);
    BezierPathBuilder::<SimpleBezierPath>::start(origin)
        .line_to(origin)
        .line_to(Coord2(origin_x + step, 1.0e-16))
        .curve_to((Coord2(origin_x + 2.0 * step, 2.0e-16),
                   Coord2(origin_x + 4.0 * step, 4.0e-16)),
                  Coord2(origin_x + 5.0 * step, 2.0e-16))
        .line_to(Coord2(origin_x + 6.0 * step, 1.0e-16))
        .line_to(origin)
        .build()
}

fn main() {
    let max = f64::MAX;
    let ulp = max - f64::from_bits(max.to_bits() - 1);
    println!("kind,name,index,a,b,c,d,e,f,g,h");
    emit_case("positive_max_adjacent", &adjacent_path(max, -ulp));
    emit_case("negative_max_adjacent", &adjacent_path(-max, ulp));

    let across_signs = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(max, 0.0))
        .line_to(Coord2(max, 0.0))
        .line_to(Coord2(-max, 1.0))
        .line_to(Coord2(-max, -1.0))
        .line_to(Coord2(max, 0.0))
        .build();
    emit_case("opposite_extreme_signs", &across_signs);
}

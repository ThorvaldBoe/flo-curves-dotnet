use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};

fn emit_case(name: &str, points: &[Coord2]) {
    match fit_curve_loop::<Curve<Coord2>>(points, 0.01) {
        None => println!("result,{name},none"),
        Some(curves) => {
            println!("result,{name},{}", curves.len());
            for (index, curve) in curves.iter().enumerate() {
                let (control1, control2) = curve.control_points();
                let start = curve.start_point();
                let end = curve.end_point();
                println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            }
        }
    }
}

fn main() {
    emit_case("empty", &[]);
    emit_case("one", &[Coord2(2.0, 3.0)]);
    emit_case("two", &[Coord2(2.0, 3.0), Coord2(8.0, 9.0)]);
}

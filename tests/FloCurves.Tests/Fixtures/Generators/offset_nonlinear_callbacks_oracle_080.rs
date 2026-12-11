use flo_curves::bezier::*;
use flo_curves::Coord2;

fn emit(name: &str, curves: Option<Vec<Curve<Coord2>>>) {
    match curves {
        None => println!("result,{name},none,0"),
        Some(curves) => {
            println!("result,{name},some,{}", curves.len());
            for (index, curve) in curves.iter().enumerate() {
                let (start, (control1, control2), end) = curve.all_points();
                println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            }
        }
    }
}

fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, -10.0)), Coord2(10.0, 0.0));
    let normal_offset = |t: f64| 0.5 + 6.0 * t * (1.0 - t);
    let tangent_offset = |t: f64| 3.0 * (2.0 * std::f64::consts::PI * t).sin()
        + 1.5 * (6.0 * std::f64::consts::PI * t).sin();

    emit("sampling", offset_lms_sampling(&curve, normal_offset, tangent_offset, 48, 0.1));
    let options = SubdivisionOffsetOptions::default()
        .with_max_distance(10.0)
        .with_max_error(0.25);
    emit("subdivisions", offset_lms_subdivisions(&curve, normal_offset, tangent_offset, &options));
}

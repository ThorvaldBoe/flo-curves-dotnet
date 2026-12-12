use flo_curves::bezier::*;
use flo_curves::Coord2;

fn curve(name: &str) -> Curve<Coord2> {
    match name {
        "zero_start_tangent" => Curve::from_points(Coord2(0.0, 0.0), (Coord2(0.0, 0.0), Coord2(1.0, 1.0)), Coord2(2.0, 0.0)),
        "zero_end_tangent" => Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 1.0), Coord2(2.0, 0.0)), Coord2(2.0, 0.0)),
        _ => unreachable!(),
    }
}

fn emit(case: &str, method: &str, curves: Option<Vec<Curve<Coord2>>>) {
    match curves {
        None => println!("result,{case},{method},none,0"),
        Some(curves) => {
            println!("result,{case},{method},some,{}", curves.len());
            for (index, curve) in curves.iter().enumerate() {
                let (p0, (p1, p2), p3) = curve.all_points();
                println!("curve,{case},{method},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1);
            }
        }
    }
}

fn main() {
    for name in ["zero_start_tangent", "zero_end_tangent"] {
        let source = curve(name);
        emit(name, "scaling", Some(offset_scaling(&source, 0.25, 1.5)));
        emit(name, "sampling", offset_lms_sampling(&source, |t| 0.25 + 1.25 * t, |_| 0.0, 16, 0.01));
        emit(name, "subdivisions", offset_lms_subdivisions(&source, |t| 0.25 + 1.25 * t, |_| 0.0,
            &SubdivisionOffsetOptions::default()));
    }
}

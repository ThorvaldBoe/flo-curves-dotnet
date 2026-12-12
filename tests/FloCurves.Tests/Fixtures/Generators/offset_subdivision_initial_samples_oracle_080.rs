use flo_curves::*;
use flo_curves::bezier::{Curve, offset_lms_subdivisions, SubdivisionOffsetOptions};

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, 10.0)),
        Coord2(10.0, 0.0),
    );
    for initial_subdivisions in 0..=4 {
        let name = format!("initial-{initial_subdivisions}");
        let options = SubdivisionOffsetOptions::default()
            .with_initial_subdivisions(initial_subdivisions)
            .with_min_distance(1000.0)
            .with_max_distance(1000.0)
            .with_max_error(1000.0);
        let curves = offset_lms_subdivisions(&curve, |t| 2.0 * t, |_| 0.0, &options)
            .expect("offset result");
        println!("result,{name},{}", curves.len());
        for (index, curve) in curves.iter().enumerate() {
            let (control1, control2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("curve,{name},{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
        }
    }
}

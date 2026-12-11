use flo_curves::*;
use flo_curves::bezier::{Curve, offset_lms_subdivisions, SubdivisionOffsetOptions};

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, 10.0)),
        Coord2(10.0, 0.0),
    );
    let start = curve.point_at_pos(0.0);
    let midpoint = curve.point_at_pos(0.5);
    let threshold = start.distance_to(&midpoint);
    println!("threshold,{threshold:.17e}");

    for (name, max_distance) in [
        ("nextafter-below", f64::from_bits(threshold.to_bits() - 1)),
        ("equal", threshold),
        ("nextafter-above", f64::from_bits(threshold.to_bits() + 1)),
    ] {
        let options = SubdivisionOffsetOptions::default()
            .with_initial_subdivisions(0)
            .with_min_distance(0.0)
            .with_max_distance(max_distance)
            .with_max_error(1000.0);
        let curves = offset_lms_subdivisions(&curve, |_| 0.0, |_| 0.0, &options)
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

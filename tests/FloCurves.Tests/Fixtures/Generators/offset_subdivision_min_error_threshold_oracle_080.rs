use flo_curves::*;
use flo_curves::bezier::{Curve, offset_lms_subdivisions, SubdivisionOffsetOptions};

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, 10.0)),
        Coord2(10.0, 0.0),
    );
    let start = curve.point_at_pos(0.0);
    let middle = curve.point_at_pos(0.5);
    let quarter = curve.point_at_pos(0.25);
    let distance = start.distance_to(&middle);
    let estimate = (start + middle) * 0.5;
    let error = estimate.distance_to(&quarter);
    println!("threshold,min-distance,{distance:.17e}");
    println!("threshold,max-error,{error:.17e}");

    let cases = [
        ("min-below", f64::from_bits(distance.to_bits() - 1), 1.0),
        ("min-equal", distance, 1.0),
        ("min-above", f64::from_bits(distance.to_bits() + 1), 1.0),
        ("error-below", 0.0, f64::from_bits(error.to_bits() - 1)),
        ("error-equal", 0.0, error),
        ("error-above", 0.0, f64::from_bits(error.to_bits() + 1)),
    ];

    for (name, min_distance, max_error) in cases {
        let options = SubdivisionOffsetOptions::default()
            .with_initial_subdivisions(0)
            .with_min_distance(min_distance)
            .with_max_distance(100.0)
            .with_max_error(max_error);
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

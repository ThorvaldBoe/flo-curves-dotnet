use flo_curves::bezier::{offset, Curve};
use flo_curves::{BezierCurve, BezierCurveFactory, Coord2};
use std::env;
use std::f64;

fn curve(points: [(f64, f64); 4]) -> Curve<Coord2> {
    Curve::from_points(Coord2(points[0].0, points[0].1),
        (Coord2(points[1].0, points[1].1), Coord2(points[2].0, points[2].1)),
        Coord2(points[3].0, points[3].1))
}

fn fmt(value: f64) -> String {
    if value.is_nan() { "NaN".into() }
    else if value == f64::INFINITY { "Infinity".into() }
    else if value == f64::NEG_INFINITY { "-Infinity".into() }
    else { format!("{value:.17}") }
}

fn main() {
    let name = env::args().nth(1).expect("case name required");
    let (points, initial, final_offset) = match name.as_str() {
        "nan_control1" => ([(0.0, 0.0), (3.0, f64::NAN), (7.0, 0.0), (10.0, 0.0)], 1.0, 2.0),
        "nan_control2" => ([(0.0, 0.0), (3.0, 0.0), (7.0, f64::NAN), (10.0, 0.0)], 1.0, 2.0),
        "positive_infinity_control1" => ([(0.0, 0.0), (3.0, f64::INFINITY), (7.0, 0.0), (10.0, 0.0)], 1.0, 2.0),
        "negative_infinity_control2" => ([(0.0, 0.0), (3.0, 0.0), (7.0, f64::NEG_INFINITY), (10.0, 0.0)], 1.0, 2.0),
        "near_zero_start_tangent" => ([(0.0, 0.0), (1e-9, 0.0), (4.0, 2.0), (5.0, 0.0)], 0.25, 1.5),
        "near_zero_end_tangent" => ([(0.0, 0.0), (1.0, 2.0), (5.0 - 1e-9, 0.0), (5.0, 0.0)], 1.5, 0.25),
        _ => panic!("unknown case {name}"),
    };
    let output = offset(&curve(points), initial, final_offset);
    if output.is_empty() { println!("{name},0"); }
    for (index, segment) in output.iter().enumerate() {
        let start = segment.start_point();
        let (control1, control2) = segment.control_points();
        let end = segment.end_point();
        let values = [start.0, start.1, control1.0, control1.1,
            control2.0, control2.1, end.0, end.1];
        print!("{name},{index}");
        for value in values { print!(",{}", fmt(value)); }
        println!();
    }
}

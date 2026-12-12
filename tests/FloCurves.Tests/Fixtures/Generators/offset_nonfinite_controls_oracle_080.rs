use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::env;

fn fmt(value: f64) -> String {
    if value.is_nan() { "NaN".into() }
    else if value == f64::INFINITY { "inf".into() }
    else if value == f64::NEG_INFINITY { "-inf".into() }
    else { format!("{value:.17}") }
}

fn emit(case: &str, method: &str, output: Option<Vec<Curve<Coord2>>>) {
    match output {
        None => println!("result,{case},{method},none,0"),
        Some(curves) => {
            println!("result,{case},{method},some,{}", curves.len());
            for (index, curve) in curves.iter().enumerate() {
                let (p0, (p1, p2), p3) = curve.all_points();
                let values = [p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1];
                print!("curve,{case},{method},{index}");
                for value in values { print!(",{}", fmt(value)); }
                println!();
            }
        }
    }
}

fn main() {
    let mut args = env::args().skip(1);
    let case = args.next().expect("case name");
    let method = args.next().expect("method name");
    let nan = f64::NAN;
    let inf = f64::INFINITY;
    let neg_inf = f64::NEG_INFINITY;
    let (points, initial, final_offset) = match case.as_str() {
        "nan_control1" => ([(0.0, 0.0), (nan, 1.0), (1.0, 1.0), (2.0, 0.0)], 1.0, 2.0),
        "nan_control2" => ([(0.0, 0.0), (1.0, 1.0), (nan, 1.0), (2.0, 0.0)], 1.0, 2.0),
        "positive_infinity_control1" => ([(0.0, 0.0), (inf, 1.0), (1.0, 1.0), (2.0, 0.0)], 1.0, 2.0),
        "negative_infinity_control2" => ([(0.0, 0.0), (1.0, 1.0), (neg_inf, 1.0), (2.0, 0.0)], 1.0, 2.0),
        _ => panic!("unknown case"),
    };
    let curve = Curve::from_points(Coord2(points[0].0, points[0].1),
        (Coord2(points[1].0, points[1].1), Coord2(points[2].0, points[2].1)),
        Coord2(points[3].0, points[3].1));

    match method.as_str() {
        "scaling" => emit(&case, &method, Some(offset_scaling(&curve, initial, final_offset))),
        "sampling" => emit(&case, &method, offset_lms_sampling(&curve,
            |t| (final_offset - initial) * t + initial, |_| 0.0, 16, 0.01)),
        "subdivisions" => {
            let options = SubdivisionOffsetOptions::default().with_initial_subdivisions(3)
                .with_min_distance(0.1).with_max_distance(30.0).with_max_error(1.0);
            emit(&case, &method, offset_lms_subdivisions(&curve,
                |t| (final_offset - initial) * t + initial, |_| 0.0, &options));
        }
        _ => panic!("unknown method"),
    }
}

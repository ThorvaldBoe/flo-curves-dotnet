use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

fn fmt(value: f64) -> String {
    format!("{value:.17e}")
}

fn main() {
    let profiles = [
        ("flat-start", 0.0, 0.0),
        ("flat-end", 1.0, 1.0),
        ("near-flat-start", 2.0f64.powi(-40), 2.0f64.powi(-30)),
        ("near-flat-end", 1.0 - 2.0f64.powi(-30), 1.0 - 2.0f64.powi(-40)),
        ("narrow-start", 1.0e-12, 1.0e-8),
        ("narrow-end", 1.0 - 1.0e-8, 1.0 - 1.0e-12),
        ("midpoint-plateau", 0.5, 0.5),
        ("midpoint-near-plateau", 0.499999999, 0.500000001),
    ];
    let parameters = [
        0.0, 1.0e-9, 1.0e-7, 1.0e-5, 1.0e-3, 0.01, 0.1, 0.3333,
        0.5, 0.9, 0.99, 0.999, 0.99999, 0.9999999, 1.0 - 1.0e-9, 1.0,
    ];

    println!("profile,profile_name,sample,t,x1,x2,rust_t");
    for (profile_index, (name, x1, x2)) in profiles.iter().enumerate() {
        let curve: Curve<Coord2> = Curve::from_points(
            Coord2(0.0, 0.0),
            (Coord2(*x1, 1.0), Coord2(*x2, -1.0)),
            Coord2(1.0, 0.25),
        );
        for (sample, t) in parameters.iter().enumerate() {
            let point = curve.point_at_pos(*t);
            let solved = curve.t_for_point(&point);
            let output = solved.map(fmt).unwrap_or_else(|| "none".to_string());
            println!("{profile_index},{name},{sample},{},{},{},{}", fmt(*t), fmt(*x1), fmt(*x2), output);
        }
    }
}

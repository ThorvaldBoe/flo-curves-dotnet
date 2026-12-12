use flo_curves::Coord2;
use flo_curves::bezier::{fit_curve_cubic, BezierCurve, Curve};

fn inputs() -> Vec<(Vec<Coord2>, Coord2, Coord2, f64)> {
    let zigzag = vec![
        Coord2(0.0, 0.0), Coord2(2.0, 6.0), Coord2(4.0, 0.0),
        Coord2(6.0, 6.0), Coord2(8.0, 0.0), Coord2(10.0, 6.0), Coord2(12.0, 0.0),
    ];
    vec![
        (vec![Coord2(2.0, 3.0), Coord2(8.0, 9.0)], Coord2(0.0, 1.0), Coord2(1.0, 0.0), 0.1),
        (vec![Coord2(1.0, 2.0), Coord2(2.0, 8.0), Coord2(4.0, 10.0), Coord2(7.0, 7.0), Coord2(10.0, 3.0)], Coord2(0.15, 0.99), Coord2(0.85, -0.52), 0.25),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), 0.01),
        (zigzag.clone(), Coord2(0.0, 0.0), Coord2(0.0, 0.0), 0.01),
        (zigzag.clone(), Coord2(0.0, 0.0), Coord2(0.2, -0.98), 0.01),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.0, 0.0), 0.01),
        (zigzag.clone(), Coord2(0.002, 0.0098), Coord2(0.002, -0.0098), 0.01),
        (zigzag.clone(), Coord2(2.0, 9.8), Coord2(2.0, -9.8), 0.01),
        (zigzag.clone(), Coord2(-0.2, -0.98), Coord2(-0.2, 0.98), 0.01),
        (zigzag.clone(), Coord2(1.0, 0.0), Coord2(-1.0, 0.0), 0.01),
        (zigzag.clone(), Coord2(0.0, 1.0), Coord2(0.0, -1.0), 0.01),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), 0.0),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), 0.001),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), 0.1),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), f64::INFINITY),
        (zigzag.clone(), Coord2(0.2, 0.98), Coord2(0.2, -0.98), f64::NAN),
        (zigzag, Coord2(0.2, 0.98), Coord2(0.2, -0.98), f64::from_bits(1)),
    ]
}

fn main() {
    for (case_id, (points, start_tangent, end_tangent, max_error)) in inputs().into_iter().enumerate() {
        let curves = fit_curve_cubic::<Curve<Coord2>>(&points, &start_tangent, &end_tangent, max_error);
        println!("case,{case_id},{}", curves.len());
        for (curve_id, curve) in curves.iter().enumerate() {
            let (c1, c2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("curve,{case_id},{curve_id},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, c1.0, c1.1, c2.0, c2.1, end.0, end.1);
        }
    }
}

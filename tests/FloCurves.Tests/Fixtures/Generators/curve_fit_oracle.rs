use flo_curves::{Coord2, Coordinate2D};
use flo_curves::bezier::{fit_curve, BezierCurve, Curve};

fn samples(case_id: usize) -> (Vec<Coord2>, f64) {
    match case_id {
        0 => (vec![
            Coord2(0.0, 0.0), Coord2(8.0, 18.0), Coord2(16.0, 31.0),
            Coord2(24.0, 34.0), Coord2(32.0, 29.0), Coord2(40.0, 15.0), Coord2(48.0, 1.0),
        ], 0.75),
        1 => ((0..=30).map(|i| {
            let u = (i as f64) / 30.0;
            Coord2(120.0*u, 80.0*u*(1.0-u)*(2.0*u-1.0) + 6.0*u)
        }).collect(), 0.35),
        2 => ((0..=200).map(|i| {
            let u = (i as f64) / 200.0;
            Coord2((i as f64)*0.5, 40.0*u*(1.0-u) + 5.0*u*(1.0-2.0*u)*(1.0-u))
        }).collect(), 0.4),
        3 => (vec![
            Coord2(0.0, 0.0), Coord2(0.0, 0.0), Coord2(1.0, 4.0),
            Coord2(2.0, 8.0), Coord2(2.0, 8.0), Coord2(3.0, 4.0),
            Coord2(4.0, 0.0), Coord2(4.0, 0.0),
        ], 0.2),
        _ => panic!("unknown case"),
    }
}

fn main() {
    println!("case,curve,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for case_id in 0..4 {
        let (points, error) = samples(case_id);
        let curves = fit_curve::<Curve<Coord2>>(&points, error).expect("fit result");
        for (curve_id, curve) in curves.iter().enumerate() {
            let (c1, c2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("{},{},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                case_id, curve_id, start.x(), start.y(), c1.x(), c1.y(), c2.x(), c2.y(), end.x(), end.y());
        }
    }
}

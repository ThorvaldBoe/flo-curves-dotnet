use flo_curves::{Coord2, Coordinate2D};
use flo_curves::bezier::{fit_curve, Curve, BezierCurve};
use std::panic::{catch_unwind, AssertUnwindSafe};
fn main() {
    let points: Vec<Coord2> = (0..9).map(|i| { let x=i as f64; Coord2(x, 0.08*x*x + 0.003*x*x*x) }).collect();
    let cases: [(&str, f64); 8] = [
        ("negative_finite", -0.5), ("negative_zero", -0.0), ("positive_zero", 0.0),
        ("positive_finite", 0.02), ("negative_infinity", f64::NEG_INFINITY),
        ("positive_infinity", f64::INFINITY), ("nan", f64::NAN), ("smallest_positive", f64::from_bits(1)),
    ];
    println!("case,status,curve,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for (case, error) in cases {
        match catch_unwind(AssertUnwindSafe(|| fit_curve::<Curve<Coord2>>(&points, error))) {
            Ok(Some(curves)) => for (i, curve) in curves.iter().enumerate() {
                let (c1,c2)=curve.control_points(); let s=curve.start_point(); let e=curve.end_point();
                println!("{case},ok,{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",s.x(),s.y(),c1.x(),c1.y(),c2.x(),c2.y(),e.x(),e.y());
            },
            Ok(None) => println!("{case},none,,,,,,,,"),
            Err(_) => println!("{case},panic,,,,,,,,"),
        }
    }
}
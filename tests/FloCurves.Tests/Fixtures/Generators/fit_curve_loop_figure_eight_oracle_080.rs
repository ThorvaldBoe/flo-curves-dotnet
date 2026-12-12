use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};
use std::f64::consts::PI;

fn main() {
    let mut samples = Vec::with_capacity(257);
    for index in 0..256 {
        let theta = 2.0 * PI * index as f64 / 256.0;
        let (x, y) = if index == 0 || index == 128 { (0.0, 0.0) }
            else { (50.0 * theta.sin(), 25.0 * (2.0 * theta).sin()) };
        samples.push(Coord2(50.0 + x, 50.0 + y));
    }
    samples.push(samples[0]);
    println!("kind,index,a,b,c,d,e,f,g,h");
    for (index, p) in samples.iter().enumerate() {
        println!("input,{index},{:.17},{:.17},,,,,,", p.0, p.1);
    }
    let fitted = fit_curve_loop::<Curve<Coord2>>(&samples, 0.2).expect("loop fit returned None");
    println!("fit_counts,{},,,,,,,,", fitted.len());
    for (index, curve) in fitted.iter().enumerate() {
        let (c1, c2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", start.0, start.1, c1.0, c1.1, c2.0, c2.1, end.0, end.1);
    }
}

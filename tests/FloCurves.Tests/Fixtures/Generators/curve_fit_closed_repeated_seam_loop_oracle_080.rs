use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};
use std::f64::consts::PI;

fn main() {
    let mut samples = Vec::with_capacity(258);
    for index in 0..=256 {
        let t = index as f64 / 256.0;
        let u = (1.0 - (PI * t).cos()) * 0.5;
        let angle = 2.0 * PI * u;
        let radius = 20.0 + 4.0 * (3.0 * angle).cos();
        let point = Coord2(50.0 + radius * angle.cos(), 50.0 + 0.7 * radius * angle.sin());
        samples.push(point);
    }
    samples[256] = samples[0];
    samples.insert(1, samples[0]);

    println!("counts,{}", samples.len());
    for (index, point) in samples.iter().enumerate() {
        println!("input,{index},{:.17},{:.17}", point.0, point.1);
    }
    let fitted = fit_curve_loop::<Curve<Coord2>>(&samples, 0.2).expect("loop fit returned None");
    println!("fit_counts,{}", fitted.len());
    for (index, curve) in fitted.iter().enumerate() {
        let (control1, control2) = curve.control_points();
        let start = curve.start_point();
        let end = curve.end_point();
        println!("curve,{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}

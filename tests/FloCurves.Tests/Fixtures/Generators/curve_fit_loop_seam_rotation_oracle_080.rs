use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};
use std::f64::consts::PI;

fn main() {
    let mut rotations: Vec<usize> = (0..256).step_by(8).chain([1usize, 31, 127]).collect();
    rotations.sort_unstable();
    rotations.dedup();
    let mut base = Vec::with_capacity(256);
    for index in 0..256 {
        let t = index as f64 / 256.0;
        let u = (1.0 - (PI * t).cos()) * 0.5;
        let angle = 2.0 * PI * u;
        let radius = 20.0 + 4.0 * (3.0 * angle).cos();
        base.push(Coord2(50.0 + radius * angle.cos(), 50.0 + 0.7 * radius * angle.sin()));
    }

    println!("kind,rotation,index,a,b,c,d,e,f,g,h");
    for rotation in rotations {
        let mut samples = Vec::with_capacity(base.len() + 1);
        samples.extend_from_slice(&base[rotation..]);
        samples.extend_from_slice(&base[..rotation]);
        samples.push(samples[0]);
        println!("rotation,{rotation},257,,,,,,,,");
        for (index, point) in samples.iter().enumerate() {
            println!("input,{rotation},{index},{:.17},{:.17},,,,,,", point.0, point.1);
        }

        let fitted = fit_curve_loop::<Curve<Coord2>>(&samples, 0.2)
            .expect("loop fit returned None");
        println!("fit_counts,{rotation},{},,,,,,,,", fitted.len());
        for (index, curve) in fitted.iter().enumerate() {
            let (control1, control2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("curve,{rotation},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
        }
    }
}
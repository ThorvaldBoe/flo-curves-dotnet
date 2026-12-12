use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};
use std::f64::consts::PI;

fn main() {
    let mut base = Vec::with_capacity(256);
    for index in 0..256 {
        let theta = PI / 2.0 + 2.0 * PI * index as f64 / 256.0;
        let point = if index == 64 || index == 192 {
            Coord2(50.0, 50.0)
        } else {
            Coord2(50.0 + 50.0 * theta.sin(), 50.0 + 25.0 * (2.0 * theta).sin())
        };
        base.push(point);
    }

    println!("kind,rotation,index,a,b,c,d,e,f,g,h");
    for rotation in 0..256 {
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

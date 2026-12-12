use flo_curves::bezier::{fit_curve_loop, Curve};
use flo_curves::{BezierCurve, Coord2};
use std::f64::consts::PI;

fn adjacent(value: f64, up: bool) -> f64 {
    let bits = value.to_bits();
    f64::from_bits(if up { bits + 1 } else { bits - 1 })
}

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

    let cases: [(&str, Vec<(usize, char, bool)>); 4] = [
        ("smooth_point_x_up", vec![(31, 'x', true)]),
        ("first_crossing_x_up", vec![(64, 'x', true)]),
        ("second_crossing_y_down", vec![(192, 'y', false)]),
        ("both_crossings_split", vec![(64, 'x', true), (192, 'x', false)]),
    ];
    println!("kind,case,index,a,b,c,d,e,f,g,h");
    for (name, perturbations) in cases {
        let mut samples = base.clone();
        println!("case,{name},{},,,,,,,,", samples.len() + 1);
        for (index, point) in base.iter().enumerate() {
            println!("base,{name},{index},{:.17},{:.17},,,,,,", point.0, point.1);
        }
        for (index, axis, up) in perturbations {
            let point = samples[index];
            samples[index] = match axis {
                'x' => Coord2(adjacent(point.0, up), point.1),
                'y' => Coord2(point.0, adjacent(point.1, up)),
                _ => unreachable!(),
            };
        }
        samples.push(samples[0]);
        for (index, point) in samples.iter().enumerate() {
            println!("input,{name},{index},{:.17},{:.17},,,,,,", point.0, point.1);
        }

        let fitted = fit_curve_loop::<Curve<Coord2>>(&samples, 0.2)
            .expect("loop fit returned None");
        println!("fit_counts,{name},{},,,,,,,,", fitted.len());
        for (index, curve) in fitted.iter().enumerate() {
            let (control1, control2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
        }
    }
}

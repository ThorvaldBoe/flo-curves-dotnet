use flo_curves::bezier::{characterize_curve, features_for_curve, Curve, CurveFeatures};
use flo_curves::{BezierCurveFactory, Coord2, Coordinate2D};
use std::env;

fn next_u64(state: &mut u64) -> u64 {
    let mut value = *state;
    value ^= value << 13;
    value ^= value >> 7;
    value ^= value << 17;
    *state = value;
    value
}

fn unit(state: &mut u64) -> f64 {
    ((next_u64(state) >> 11) as f64) / ((1u64 << 53) as f64)
}

fn signed(state: &mut u64) -> f64 {
    unit(state) * 2.0 - 1.0
}

fn points(index: usize, state: &mut u64) -> [Coord2; 4] {
    match index % 4 {
        0 => std::array::from_fn(|_| Coord2(signed(state) * 500.0, signed(state) * 500.0)),
        1 => {
            let p0 = Coord2(signed(state) * 100.0, signed(state) * 100.0);
            let delta = Coord2(signed(state) * 100.0, signed(state) * 100.0);
            let p3 = p0 + delta;
            let length = (delta.x() * delta.x() + delta.y() * delta.y()).sqrt();
            let normal = Coord2(-delta.y() / length, delta.x() / length);
            let epsilon = 10.0f64.powf(-12.0 + unit(state) * 10.0);
            let t1 = unit(state);
            let t2 = unit(state);
            [
                p0,
                p0 + delta * t1 + normal * (signed(state) * epsilon),
                p0 + delta * t2 + normal * (signed(state) * epsilon),
                p3,
            ]
        }
        2 => {
            let p0 = Coord2(signed(state) * 20.0, signed(state) * 20.0);
            let p3 = Coord2(signed(state) * 20.0, signed(state) * 20.0);
            let p1 = if index & 1 == 0 { p0 } else { p3 };
            let p2 = if index & 2 == 0 { p3 } else { p0 };
            [p0, p1, p2, p3]
        }
        _ => {
            let scale = 10.0f64.powf(-8.0 + unit(state) * 16.0);
            let offset = if index & 4 == 0 { 0.0 } else { signed(state) * 1.0e10 };
            std::array::from_fn(|_| Coord2(offset + signed(state) * scale, -offset + signed(state) * scale))
        }
    }
}

fn feature_values(features: CurveFeatures) -> (&'static str, f64, f64) {
    match features {
        CurveFeatures::Point => ("Point", 0.0, 0.0),
        CurveFeatures::Linear => ("Linear", 0.0, 0.0),
        CurveFeatures::Arch => ("Arch", 0.0, 0.0),
        CurveFeatures::SingleInflectionPoint(t) => ("SingleInflectionPoint", t, 0.0),
        CurveFeatures::DoubleInflectionPoint(t1, t2) => ("DoubleInflectionPoint", t1, t2),
        CurveFeatures::Parabolic => ("Parabolic", 0.0, 0.0),
        CurveFeatures::Cusp => ("Cusp", 0.0, 0.0),
        CurveFeatures::Loop(t1, t2) => ("Loop", t1, t2),
    }
}

fn main() {
    let count = env::args().nth(1).and_then(|arg| arg.parse::<usize>().ok()).unwrap_or(1024);
    let mut state = 0xA076_1D64_78BD_642Fu64;
    println!("index,p0x,p0y,p1x,p1y,p2x,p2y,p3x,p3y,category,feature,t1,t2");
    for index in 0..count {
        let [p0, p1, p2, p3] = points(index, &mut state);
        let curve = Curve::from_points(p0, (p1, p2), p3);
        let category = characterize_curve(&curve);
        let (feature, t1, t2) = feature_values(features_for_curve(&curve, 0.01));
        println!(
            "{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{category:?},{feature},{t1:.17},{t2:.17}",
            p0.x(), p0.y(), p1.x(), p1.y(), p2.x(), p2.y(), p3.x(), p3.y()
        );
    }
}

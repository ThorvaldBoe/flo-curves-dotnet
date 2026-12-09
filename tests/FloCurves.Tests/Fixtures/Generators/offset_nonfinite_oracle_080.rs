use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::{env, fs, io::{self, Write}};

fn emit(case: &str, method: &str, curves: Option<Vec<Curve<Coord2>>>) {
    match curves {
        None => println!("result,{case},{method},none,0"),
        Some(curves) => {
            println!("result,{case},{method},some,{}", curves.len());
            for (index, curve) in curves.iter().enumerate() {
                let (p0, (p1, p2), p3) = curve.all_points();
                println!("curve,{case},{method},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1);
            }
        }
    }
    io::stdout().flush().unwrap();
}

fn main() {
    let path = env::args().nth(1).expect("input CSV");
    for line in fs::read_to_string(path).unwrap().lines() {
        let fields: Vec<&str> = line.split(',').collect();
        assert_eq!(fields.len(), 14, "{line}");
        let value = |index: usize| fields[index].parse::<f64>().unwrap();
        let case = fields[0];
        let scale = value(1);
        let initial = value(4);
        let final_offset = value(5);
        let curve = Curve::from_points(
            Coord2(value(6), value(7)),
            (Coord2(value(8), value(9)), Coord2(value(10), value(11))),
            Coord2(value(12), value(13)),
        );

        emit(case, "scaling", Some(offset_scaling(&curve, initial, final_offset)));
        emit(case, "sampling", offset_lms_sampling(
            &curve,
            |t| (final_offset - initial) * t + initial,
            |_| 0.0,
            16,
            scale * 0.01,
        ));
        let options = SubdivisionOffsetOptions::default()
            .with_initial_subdivisions(3)
            .with_min_distance(0.1 * scale)
            .with_max_distance(30.0 * scale)
            .with_max_error(scale);
        emit(case, "subdivisions", offset_lms_subdivisions(
            &curve,
            |t| (final_offset - initial) * t + initial,
            |_| 0.0,
            &options,
        ));
    }
}

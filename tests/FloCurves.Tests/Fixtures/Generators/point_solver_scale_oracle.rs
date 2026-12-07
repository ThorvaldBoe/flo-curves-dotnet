use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;
use std::fs;

fn fmt(v: f64) -> String { format!("{v:.17e}") }
fn main() {
    let path = std::env::args().nth(1).expect("fixture path");
    let input = fs::read_to_string(path).expect("read input fixture");
    println!("case,sample,scale,offset,expected_t,result_kind,rust_t");
    for line in input.lines().skip(1) {
        let row: Vec<_> = line.split(',').collect();
        let scale: f64 = row[2].parse().unwrap();
        let offset: f64 = row[3].parse().unwrap();
        let expected: f64 = row[4].parse().unwrap();
        let base_y = -offset * 0.37;
        let curve = Curve::<Coord2>::from_points(
            Coord2(offset, base_y),
            (Coord2(offset + scale * 0.2, base_y + scale * 1.2),
             Coord2(offset + scale * 0.8, base_y - scale * 0.5)),
            Coord2(offset + scale, base_y + scale * 0.3));
        let target = curve.point_at_pos(expected);
        let result = curve.t_for_point(&target);
        let (kind, value) = match result {
            Some(t) => ("some", fmt(t)),
            None => ("none", String::new()),
        };
        println!("{},{},{},{},{},{},{}", row[0], row[1], row[2], row[3], row[4], kind, value);
    }
}
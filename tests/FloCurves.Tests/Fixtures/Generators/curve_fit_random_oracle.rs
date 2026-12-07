use flo_curves::{Coord2, Coordinate2D};
use flo_curves::bezier::{fit_curve, BezierCurve, Curve};
use std::collections::BTreeMap;
use std::fs;

fn main() {
    let input_path = std::env::args().nth(1).expect("input CSV path");
    let input = fs::read_to_string(input_path).expect("read input CSV");
    let mut cases: BTreeMap<usize, (f64, Vec<(usize, Coord2)>)> = BTreeMap::new();

    for line in input.lines().skip(1) {
        let fields: Vec<_> = line.split(',').collect();
        let case_id: usize = fields[0].parse().expect("case id");
        let point_id: usize = fields[1].parse().expect("point id");
        let max_error: f64 = fields[2].parse().expect("max error");
        let x: f64 = fields[3].parse().expect("x");
        let y: f64 = fields[4].parse().expect("y");
        let case = cases.entry(case_id).or_insert_with(|| (max_error, Vec::new()));
        assert_eq!(case.0, max_error, "max error changed within case {case_id}");
        case.1.push((point_id, Coord2(x, y)));
    }

    println!("case,curve,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for (case_id, (max_error, mut indexed_points)) in cases {
        indexed_points.sort_by_key(|(point_id, _)| *point_id);
        let points: Vec<_> = indexed_points.into_iter().map(|(_, point)| point).collect();
        let curves = fit_curve::<Curve<Coord2>>(&points, max_error)
            .unwrap_or_else(|| panic!("no fit for case {}", case_id));

        for (curve_id, curve) in curves.iter().enumerate() {
            let (control1, control2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("{case_id},{curve_id},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.x(), start.y(), control1.x(), control1.y(), control2.x(), control2.y(), end.x(), end.y());
        }
    }
}

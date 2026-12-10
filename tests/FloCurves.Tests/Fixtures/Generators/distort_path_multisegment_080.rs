use flo_curves::bezier::distort_path;
use flo_curves::bezier::path::{BezierPathBuilder, SimpleBezierPath};
use flo_curves::{BezierCurve, Coord2};
use std::cell::RefCell;

fn main() {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(2.0, 2.0), Coord2(4.0, 2.0)), Coord2(6.0, 0.0))
        .curve_to((Coord2(8.0, -2.0), Coord2(10.0, -2.0)), Coord2(12.0, 0.0))
        .build();
    let calls = RefCell::new(Vec::new());
    let output: SimpleBezierPath = distort_path(&path, |point, curve, t| {
        calls.borrow_mut().push((curve.start_point(), curve.end_point(), t));
        let (c1, c2) = curve.control_points();
        Coord2(point.0, point.1 + 0.1 * t * (1.0 - t) * (c1.1 + c2.1))
    }, 1.0, 0.25).unwrap();
    println!("start,{:.17e},{:.17e}", output.0.0, output.0.1);
    println!("segments,{}", output.1.len());
    for (index, (c1, c2, end)) in output.1.iter().enumerate() {
        println!("segment,{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            c1.0, c1.1, c2.0, c2.1, end.0, end.1);
    }
    for (index, (start, end, t)) in calls.into_inner().iter().enumerate() {
        println!("call,{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            start.0, start.1, end.0, end.1, t);
    }
}
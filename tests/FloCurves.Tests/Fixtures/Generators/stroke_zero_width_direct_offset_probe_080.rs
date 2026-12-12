use flo_curves::bezier::{offset_lms_subdivisions, Curve, SubdivisionOffsetOptions};
use flo_curves::{BezierCurveFactory, Coord2};
use std::env;

fn curve_for(name: &str) -> Curve<Coord2> {
    match name {
        "constant" => Curve::from_points(
            Coord2(2.0, 3.0),
            (Coord2(2.0, 3.0), Coord2(2.0, 3.0)),
            Coord2(2.0, 3.0),
        ),
        "horizontal" => Curve::from_points(
            Coord2(0.0, 0.0),
            (Coord2(3.0, 0.0), Coord2(6.0, 0.0)),
            Coord2(9.0, 0.0),
        ),
        _ => panic!("unknown case: {name}"),
    }
}

fn main() {
    let name = env::args().nth(1).expect("case name");
    let curve = curve_for(&name);
    let options = SubdivisionOffsetOptions::default().with_max_distance(0.0);

    eprintln!("START_DIRECT,{name}");
    let result = offset_lms_subdivisions(&curve, |_| 0.0, |_| 0.0, &options);
    eprintln!("DONE_DIRECT,{name},{}", result.as_ref().map_or(0, |items| items.len()));
    println!("RESULT,{name},{}", result.map_or(0, |items| items.len()));
}

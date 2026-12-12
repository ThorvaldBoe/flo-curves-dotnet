use flo_curves::bezier::path::*;
use flo_curves::bezier::Curve;
use flo_curves::*;

fn number(value: f64) -> String {
    if value.is_nan() { "NaN".to_string() }
    else if value == f64::INFINITY { "Infinity".to_string() }
    else if value == f64::NEG_INFINITY { "-Infinity".to_string() }
    else { format!("{value:.17e}") }
}

fn emit_case(name: &str, path: &SimpleBezierPath) {
    println!("case,{name}");
    for (index, curve) in path.to_curves::<Curve<Coord2>>().iter().enumerate() {
        let start = curve.start_point();
        let (c1, c2) = curve.control_points();
        let end = curve.end_point();
        println!("curve,{name},original,{index},{},{},{},{},{},{},{},{}",
            number(start.0), number(start.1), number(c1.0), number(c1.1),
            number(c2.0), number(c2.1), number(end.0), number(end.1));
    }
    for (index, curve) in path.reversed::<SimpleBezierPath>().to_curves::<Curve<Coord2>>().iter().enumerate() {
        let start = curve.start_point();
        let (c1, c2) = curve.control_points();
        let end = curve.end_point();
        println!("curve,{name},reversed,{index},{},{},{},{},{},{},{},{}",
            number(start.0), number(start.1), number(c1.0), number(c1.1),
            number(c2.0), number(c2.1), number(end.0), number(end.1));
    }
    let exact: Bounds<Coord2> = path_bounding_box(path);
    let fast: Bounds<Coord2> = path_fast_bounding_box(path);
    for (kind, bounds) in [("exact", exact), ("fast", fast)] {
        println!("bounds,{name},{kind},{},{},{},{}", number(bounds.min().0),
            number(bounds.min().1), number(bounds.max().0), number(bounds.max().1));
    }
    println!("winding,{name},{}", path.is_clockwise());
}

fn main() {
    let nan = f64::NAN;
    let inf = f64::INFINITY;
    let ninf = f64::NEG_INFINITY;
    let cases: Vec<(&str, SimpleBezierPath)> = vec![
        ("nan-start", (Coord2(nan, 0.0), vec![(Coord2(1.0, 2.0), Coord2(2.0, 3.0), Coord2(3.0, 4.0))])),
        ("nan-control", (Coord2(0.0, 0.0), vec![(Coord2(nan, 1.0), Coord2(2.0, 3.0), Coord2(4.0, 4.0))])),
        ("nan-end", (Coord2(0.0, 0.0), vec![(Coord2(1.0, 2.0), Coord2(2.0, 3.0), Coord2(nan, 4.0))])),
        ("infinite-control", (Coord2(0.0, 0.0), vec![(Coord2(inf, 1.0), Coord2(2.0, 3.0), Coord2(4.0, 4.0))])),
        ("mixed-infinities", (Coord2(ninf, 0.0), vec![(Coord2(0.0, inf), Coord2(1.0, ninf), Coord2(1.0, 0.0))])),
    ];
    for (name, path) in cases { emit_case(name, &path); }
}
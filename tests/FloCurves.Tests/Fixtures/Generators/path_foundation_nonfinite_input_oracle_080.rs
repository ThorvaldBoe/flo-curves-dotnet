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
    let mut cases: Vec<(String, SimpleBezierPath)> = vec![
        ("nan-start".to_string(), (Coord2(nan, 0.0), vec![(Coord2(1.0, 2.0), Coord2(2.0, 3.0), Coord2(3.0, 4.0))])),
        ("nan-control".to_string(), (Coord2(0.0, 0.0), vec![(Coord2(nan, 1.0), Coord2(2.0, 3.0), Coord2(4.0, 4.0))])),
        ("nan-end".to_string(), (Coord2(0.0, 0.0), vec![(Coord2(1.0, 2.0), Coord2(2.0, 3.0), Coord2(nan, 4.0))])),
        ("infinite-control".to_string(), (Coord2(0.0, 0.0), vec![(Coord2(inf, 1.0), Coord2(2.0, 3.0), Coord2(4.0, 4.0))])),
        ("mixed-infinities".to_string(), (Coord2(ninf, 0.0), vec![(Coord2(0.0, inf), Coord2(1.0, ninf), Coord2(1.0, 0.0))])),
    ];
    let special = [("nan", nan), ("posinf", inf), ("neginf", ninf)];
    for slot in 0..8 {
        for (label, value) in special {
            let mut coordinates = [0.0, 0.0, 1.0, 2.0, 2.0, 3.0, 3.0, 4.0];
            coordinates[slot] = value;
            let name = format!("slot-{slot}-{label}");
            let path = (
                Coord2(coordinates[0], coordinates[1]),
                vec![(
                    Coord2(coordinates[2], coordinates[3]),
                    Coord2(coordinates[4], coordinates[5]),
                    Coord2(coordinates[6], coordinates[7]),
                )],
            );
            cases.push((name, path));
        }
    }
    for slot in 0..14 {
        for (label, value) in special {
            let mut coordinates = [0.0, 0.0, 1.0, 2.0, 2.0, 3.0, 3.0, 4.0, 4.0, 5.0, 5.0, 6.0, 6.0, 7.0];
            coordinates[slot] = value;
            let name = format!("multi-slot-{slot}-{label}");
            let path = (
                Coord2(coordinates[0], coordinates[1]),
                vec![
                    (
                        Coord2(coordinates[2], coordinates[3]),
                        Coord2(coordinates[4], coordinates[5]),
                        Coord2(coordinates[6], coordinates[7]),
                    ),
                    (
                        Coord2(coordinates[8], coordinates[9]),
                        Coord2(coordinates[10], coordinates[11]),
                        Coord2(coordinates[12], coordinates[13]),
                    ),
                ],
            );
            cases.push((name, path));
        }
    }
    for slot in 0..10 {
        for (label, value) in special {
            let mut coordinates = [0.0, 0.0, 1.0, 2.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0];
            coordinates[slot] = value;
            let name = format!("builder-line-curve-slot-{slot}-{label}");
            let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(coordinates[0], coordinates[1]))
                .line_to(Coord2(coordinates[2], coordinates[3]))
                .curve_to(
                    (Coord2(coordinates[4], coordinates[5]), Coord2(coordinates[6], coordinates[7])),
                    Coord2(coordinates[8], coordinates[9]),
                )
                .build();
            cases.push((name, path));
        }
    }
    for slot in 0..12 {
        for (label, value) in special {
            let mut coordinates = [0.0, 0.0, 1.0, 2.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0, 8.0, 9.0];
            coordinates[slot] = value;
            let name = format!("builder-line-curve-line-slot-{slot}-{label}");
            let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(coordinates[0], coordinates[1]))
                .line_to(Coord2(coordinates[2], coordinates[3]))
                .curve_to(
                    (Coord2(coordinates[4], coordinates[5]), Coord2(coordinates[6], coordinates[7])),
                    Coord2(coordinates[8], coordinates[9]),
                )
                .line_to(Coord2(coordinates[10], coordinates[11]))
                .build();
            cases.push((name, path));
        }
    }
    for segment_count in [4, 5, 6] {
        let mut base = vec![0.0f64; 2 + 6 * segment_count];
        for segment in 0..segment_count {
            let offset = 2 + 6 * segment;
            base[offset] = (1 + 3 * segment) as f64;
            base[offset + 1] = (2 + 3 * segment) as f64;
            base[offset + 2] = (2 + 3 * segment) as f64;
            base[offset + 3] = (3 + 3 * segment) as f64;
            base[offset + 4] = (3 + 3 * segment) as f64;
            base[offset + 5] = (4 + 3 * segment) as f64;
        }
        for slot in 0..base.len() {
            for (label, value) in special {
                let mut coordinates = base.clone();
                coordinates[slot] = value;
                let name = format!("long-{segment_count}-segment-slot-{slot}-{label}");
                let start = Coord2(coordinates[0], coordinates[1]);
                let segments = (0..segment_count).map(|segment| {
                    let offset = 2 + 6 * segment;
                    (Coord2(coordinates[offset], coordinates[offset + 1]),
                     Coord2(coordinates[offset + 2], coordinates[offset + 3]),
                     Coord2(coordinates[offset + 4], coordinates[offset + 5]))
                }).collect();
                cases.push((name, (start, segments)));
            }
        }
    }
    for (name, path) in cases { emit_case(&name, &path); }
}

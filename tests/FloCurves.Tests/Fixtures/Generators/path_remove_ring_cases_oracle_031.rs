use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn circle(radius: f64) -> SimpleBezierPath {
    Circle::new(Coord2(2.0, 2.0), radius).to_path::<SimpleBezierPath>()
}

fn main() {
    let case = std::env::args().nth(1).expect("case name");
    let outer = circle(2.0);
    let inner = circle(if case == "offset38" || case == "offset40" { 1.7 } else { 1.5 });
    let mut inputs = match case.as_str() {
        "circle" => vec![outer.clone()],
        "ring" => vec![outer.clone(), inner.clone()],
        "bar" | "offset38" | "offset40" => {
            let (left, right, top, bottom) = match case.as_str() {
                "bar" => (0.2, 3.8, 2.1, 1.9),
                "offset38" => (0.2, 3.8, 1.1, 0.9),
                "offset40" => (0.2, 4.0, 1.1, 0.9),
                _ => unreachable!(),
            };
            let bar = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, bottom))
                .line_to(Coord2(left, top)).line_to(Coord2(right, top))
                .line_to(Coord2(right, bottom)).line_to(Coord2(left, bottom)).build();
            vec![outer.clone(), inner.clone(), bar]
        }
        "crosses" => {
            let horizontal = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.2, 1.9))
                .line_to(Coord2(0.2, 2.1)).line_to(Coord2(3.8, 2.1)).line_to(Coord2(3.8, 1.9)).build();
            let vertical = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.9, 0.2))
                .line_to(Coord2(2.1, 0.2)).line_to(Coord2(2.1, 3.8)).line_to(Coord2(1.9, 3.8)).build();
            vec![outer.clone(), inner.clone(), horizontal, vertical]
        }
        _ => panic!("unknown case: {case}"),
    };
    let tolerance = if case == "circle" { 0.1 } else { 0.01 };
    let result: Vec<SimpleBezierPath> = path_remove_interior_points(&inputs, tolerance);
    println!("counts,{}", result.len());
    for (path_index, (path_start, segments)) in result.iter().enumerate() {
        println!("path,{path_index},{:.17},{:.17},{}", path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!("segment,{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = *end;
        }
    }
}
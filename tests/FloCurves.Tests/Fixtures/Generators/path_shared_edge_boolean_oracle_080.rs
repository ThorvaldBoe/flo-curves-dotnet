use flo_curves::*;
use flo_curves::bezier::path::*;

fn rectangle(left: f64, top: f64, right: f64, bottom: f64) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, top))
        .line_to(Coord2(right, top))
        .line_to(Coord2(right, bottom))
        .line_to(Coord2(left, bottom))
        .line_to(Coord2(left, top))
        .build()
}

fn dump(paths: &[SimpleBezierPath]) {
    println!("counts,{}", paths.len());
    for (path_index, (path_start, segments)) in paths.iter().enumerate() {
        println!("path,{path_index},{:.17},{:.17},{}", path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!("segment,{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = *end;
        }
    }
}

fn main() {
    let args: Vec<String> = std::env::args().collect();
    let operation = args.get(1).expect("operation: add, intersect, or subtract");
    let swap_operands = args.get(2).map(|value| value == "1").unwrap_or(false);
    let reverse_outer = args.get(3).map(|value| value == "1").unwrap_or(false);
    let reverse_bar = args.get(4).map(|value| value == "1").unwrap_or(false);
    let mut outer = rectangle(0.0, 0.0, 4.0, 4.0);
    // This contained bar shares its entire bottom edge with part of the outer rectangle's bottom edge.
    let mut attached_bar = rectangle(1.0, 2.0, 3.0, 4.0);
    if reverse_outer { outer = outer.reversed::<SimpleBezierPath>(); }
    if reverse_bar { attached_bar = attached_bar.reversed::<SimpleBezierPath>(); }
    let (first, second) = if swap_operands {
        (vec![attached_bar], vec![outer])
    } else {
        (vec![outer], vec![attached_bar])
    };
    let result = match operation.as_str() {
        "add" => path_add::<SimpleBezierPath>(&first, &second, 0.01),
        "intersect" => path_intersect::<SimpleBezierPath>(&first, &second, 0.01),
        "subtract" => path_sub::<SimpleBezierPath>(&first, &second, 0.01),
        _ => panic!("unknown operation: {}", operation),
    };
    dump(&result);
}

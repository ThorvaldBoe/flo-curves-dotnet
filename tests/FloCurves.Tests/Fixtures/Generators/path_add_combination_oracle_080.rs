use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn main() {
    let case = std::env::args().nth(1).expect("case: overlap or series");
    let expression = match case.as_str() {
        "overlap" => PathCombine::Add(vec![
            PathCombine::Path(vec![Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>()]),
            PathCombine::Path(vec![Circle::new(Coord2(7.0, 5.0), 4.0).to_path::<SimpleBezierPath>()]),
        ]),
        "series" => PathCombine::Add((0..4).map(|index|
            PathCombine::Path(vec![Circle::new(Coord2(5.0 + index as f64 * 2.0, 4.0), 4.0).to_path::<SimpleBezierPath>()])
        ).collect()),
        _ => panic!("unknown case: {}", case),
    };
    let result = path_combine::<SimpleBezierPath>(expression, 0.01);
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

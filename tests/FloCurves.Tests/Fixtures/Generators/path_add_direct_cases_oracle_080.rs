use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn main() {
    let case = std::env::args().nth(1).expect("case: identical, very_close, reversed, nested, near, or disjoint");
    let (first, second, tolerance) = match case.as_str() {
        "identical" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            0.01,
        ),
        "very_close" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(5.01, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            0.01,
        ),
        "reversed" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(7.0, 5.0), 4.0).to_path::<SimpleBezierPath>().reversed::<SimpleBezierPath>(),
            0.01,
        ),
        "nested" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(5.0, 5.0), 3.9).to_path::<SimpleBezierPath>(),
            0.01,
        ),
        "near" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(12.9, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            0.01,
        ),
        "disjoint" => (
            Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            Circle::new(Coord2(20.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
            0.1,
        ),
        _ => panic!("unknown case: {}", case),
    };
    let result = path_add::<SimpleBezierPath>(&vec![first], &vec![second], tolerance);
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

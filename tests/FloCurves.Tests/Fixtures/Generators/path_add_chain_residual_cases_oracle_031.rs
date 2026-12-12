use flo_curves::arc::*;
use flo_curves::bezier::path::*;
use flo_curves::geo::Coord2;

fn emit(paths: &[SimpleBezierPath]) {
    println!("counts,{}", paths.len());
    for (path_index, (path_start, segments)) in paths.iter().enumerate() {
        println!("path,{path_index},{:.17},{:.17},{}", path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!("segment,{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = *end;
        }
    }
}
fn main() {
    let case = std::env::args().nth(1).expect("circles or rectangles");
    let (first, second, tolerance) = match case.as_str() {
        "circles" => (vec![Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>()], vec![Circle::new(Coord2(7.0, 5.0), 4.0).to_path::<SimpleBezierPath>()], 0.01),
        "rectangles" => {
            let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0,1.0)).line_to(Coord2(5.0,1.0)).line_to(Coord2(5.0,5.0)).line_to(Coord2(1.0,5.0)).line_to(Coord2(1.0,1.0)).build();
            let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(3.0,3.0)).line_to(Coord2(7.0,3.0)).line_to(Coord2(7.0,7.0)).line_to(Coord2(3.0,7.0)).line_to(Coord2(3.0,3.0)).build();
            (vec![first], vec![second], 0.01)
        },
        _ => panic!("unknown case: {case}"),
    };
    let result = path_add_chain::<SimpleBezierPath, SimpleBezierPath>(&vec![first, second], tolerance);
    emit(&result);
}
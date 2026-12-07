use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn main() {
    let circle1 = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let inner_circle1 = Circle::new(Coord2(5.0, 5.0), 3.9).to_path::<SimpleBezierPath>();
    let circle2 = Circle::new(Coord2(9.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let inner_circle2 = Circle::new(Coord2(9.0, 5.0), 3.9).to_path::<SimpleBezierPath>();
    let combined = path_add::<SimpleBezierPath>(
        &vec![circle1, inner_circle1],
        &vec![circle2, inner_circle2],
        0.09,
    );
    println!("count,{}", combined.len());
    for (path_index, (path_start, segments)) in combined.iter().enumerate() {
        println!("path,{path_index},{:.17},{:.17},{}", path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!(
                "segment,{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1
            );
            start = *end;
        }
    }
}

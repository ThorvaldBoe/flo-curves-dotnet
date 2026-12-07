use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn main() {
    let outer = Circle::new(Coord2(2.0, 2.0), 2.0).to_path::<SimpleBezierPath>();
    let inner = Circle::new(Coord2(2.0, 2.0), 1.5).to_path::<SimpleBezierPath>();
    // Same closed crossbar as arithmetic_add.rs, with traversal reversed.
    let crossbar = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(3.8, 1.9))
        .line_to(Coord2(3.8, 2.1)).line_to(Coord2(0.2, 2.1))
        .line_to(Coord2(0.2, 1.9)).line_to(Coord2(3.8, 1.9)).build();
    let result = path_remove_interior_points::<_, SimpleBezierPath>(&vec![outer, inner, crossbar], 0.01);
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
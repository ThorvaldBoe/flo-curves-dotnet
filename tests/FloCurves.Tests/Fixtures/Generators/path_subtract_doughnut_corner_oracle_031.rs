use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn emit_paths(paths: &[SimpleBezierPath]) {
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
    match std::env::args().nth(1).as_deref() {
        Some("doughnut") => {
            let outer = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
            let inner = Circle::new(Coord2(5.0, 5.0), 3.9).to_path::<SimpleBezierPath>();
            emit_paths(&path_sub::<_, _, SimpleBezierPath>(&vec![outer], &vec![inner], 0.01));
        }
        Some("corner") => {
            let subject = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0,1.0))
                .line_to(Coord2(5.0,1.0)).line_to(Coord2(5.0,5.0)).line_to(Coord2(1.0,5.0))
                .line_to(Coord2(1.0,1.0)).build();
            let cutter = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(4.0,4.0))
                .line_to(Coord2(6.0,4.0)).line_to(Coord2(6.0,6.0)).line_to(Coord2(4.0,6.0))
                .line_to(Coord2(4.0,4.0)).build();
            emit_paths(&path_sub::<_, _, SimpleBezierPath>(&vec![subject], &vec![cutter], 0.01));
        }
        _ => panic!("supply doughnut or corner"),
    }
}
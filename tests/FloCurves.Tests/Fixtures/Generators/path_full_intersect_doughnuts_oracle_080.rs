use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn emit_paths(kind: &str, paths: &[SimpleBezierPath]) {
    for (path_index, (path_start, segments)) in paths.iter().enumerate() {
        println!("path,{kind},{path_index},{:.17},{:.17},{}", path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!(
                "segment,{kind},{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1
            );
            start = *end;
        }
    }
}

fn main() {
    let first = vec![
        Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
        Circle::new(Coord2(5.0, 5.0), 3.9).to_path::<SimpleBezierPath>(),
    ];
    let second = vec![
        Circle::new(Coord2(9.0, 5.0), 4.0).to_path::<SimpleBezierPath>(),
        Circle::new(Coord2(9.0, 5.0), 3.9).to_path::<SimpleBezierPath>(),
    ];
    let result = path_full_intersect::<SimpleBezierPath>(&first, &second, 0.1);
    println!("counts,{},{},{}", result.intersecting_path.len(), result.exterior_paths[0].len(), result.exterior_paths[1].len());
    emit_paths("I", &result.intersecting_path);
    emit_paths("A", &result.exterior_paths[0]);
    emit_paths("B", &result.exterior_paths[1]);
}

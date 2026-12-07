use flo_curves::geo::*;
use flo_curves::bezier::path::*;
use flo_curves::arc::*;

fn main() {
    let source = Circle::new(Coord2(100.0, 200.0), 20.0).to_path::<SimpleBezierPath>();
    let options = StrokeOptions::default()
        .with_accuracy(0.002)
        .with_min_sample_distance(0.001)
        .with_join(LineJoin::Miter);
    let result = stroke_path::<SimpleBezierPath, _>(&source, 3.0, &options);

    println!("path,segments,start_x,start_y,segment,start_x,start_y,control1_x,control1_y,control2_x,control2_y,end_x,end_y");
    for (path_index, (path_start, segments)) in result.iter().enumerate() {
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!("{path_index},{},{:.17},{:.17},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                segments.len(), path_start.0, path_start.1, start.0, start.1,
                control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = *end;
        }
    }
}

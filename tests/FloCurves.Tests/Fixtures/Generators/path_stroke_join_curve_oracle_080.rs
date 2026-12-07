use flo_curves::geo::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;

fn main() {
    let source = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .line_to(Coord2(5.0, 0.0))
        .curve_to((Coord2(7.0, 0.0), Coord2(8.0, 2.0)), Coord2(8.0, 5.0))
        .build();

    println!("join,path,segments,start_x,start_y,segment,start_x,start_y,control1_x,control1_y,control2_x,control2_y,end_x,end_y");
    for (join_name, join) in [
        ("bevel", LineJoin::Bevel),
        ("round", LineJoin::Round),
        ("miter", LineJoin::Miter),
    ] {
        let options = StrokeOptions::default()
            .with_accuracy(0.002)
            .with_min_sample_distance(0.001)
            .with_join(join);
        let result = stroke_path::<SimpleBezierPath, _>(&source, 2.0, &options);
        for (path_index, (path_start, segments)) in result.iter().enumerate() {
            let mut start = *path_start;
            if segments.is_empty() {
                println!("{join_name},{path_index},0,{:.17},{:.17},-1,0,0,0,0,0,0,0,0", path_start.0, path_start.1);
            }
            for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
                println!("{join_name},{path_index},{},{:.17},{:.17},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    segments.len(), path_start.0, path_start.1, start.0, start.1,
                    control1.0, control1.1, control2.0, control2.1, end.0, end.1);
                start = *end;
            }
        }
    }
}

use flo_curves::geo::*;
use flo_curves::bezier::path::*;

fn main() {
    let source = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-10.0, -1.0))
        .curve_to((Coord2(-6.666666666666667, -1.0), Coord2(-3.333333333333333, -1.0)), Coord2(0.0, -1.0))
        .curve_to((Coord2(1.3333333333333333, -1.0), Coord2(1.3333333333333333, 1.0)), Coord2(0.0, 1.0))
        .curve_to((Coord2(-3.333333333333333, 1.0), Coord2(-6.666666666666667, 1.0)), Coord2(-10.0, 1.0))
        .build();

    println!("case,path,segments,start_x,start_y,segment,start_x,start_y,control1_x,control1_y,control2_x,control2_y,end_x,end_y");
    for (width_name, width) in [("w1", 1.0), ("w1_9", 1.9), ("w2_1", 2.1), ("w3_5", 3.5)] {
        for (join_name, join) in [("bevel", LineJoin::Bevel), ("round", LineJoin::Round), ("miter", LineJoin::Miter)] {
            for cleanup in [false, true] {
                let case_name = format!("{width_name}_{join_name}_{}", if cleanup { "cleanup" } else { "keep" });
                let mut options = StrokeOptions::default()
                    .with_accuracy(0.002)
                    .with_min_sample_distance(0.001)
                    .with_join(join);
                if cleanup { options = options.with_remove_interior_points(); }
                let result = stroke_path::<SimpleBezierPath, _>(&source, width, &options);
                for (path_index, (path_start, segments)) in result.iter().enumerate() {
                    let mut start = *path_start;
                    if segments.is_empty() {
                        println!("{case_name},{path_index},0,{:.17},{:.17},-1,0,0,0,0,0,0,0,0", path_start.0, path_start.1);
                    }
                    for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
                        println!("{case_name},{path_index},{},{:.17},{:.17},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                            segments.len(), path_start.0, path_start.1, start.0, start.1,
                            control1.0, control1.1, control2.0, control2.1, end.0, end.1);
                        start = *end;
                    }
                }
            }
        }
    }
}

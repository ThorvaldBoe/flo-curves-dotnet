use flo_curves::geo::*;
use flo_curves::bezier::path::*;

fn main() {
    let source = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-6.0, 0.0))
        .curve_to((Coord2(-4.0, 5.0), Coord2(-1.0, 5.0)), Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, -2.0), Coord2(2.0, -4.0)), Coord2(3.0, -1.0))
        .curve_to((Coord2(4.0, 2.0), Coord2(6.0, 3.0)), Coord2(8.0, 1.0))
        .build();

    println!("case,path,segments,start_x,start_y,segment,start_x,start_y,control1_x,control1_y,control2_x,control2_y,end_x,end_y");
    for (case_name, width, join) in [
        ("narrow_bevel", 1.25, LineJoin::Bevel),
        ("narrow_round", 1.25, LineJoin::Round),
        ("narrow_miter", 1.25, LineJoin::Miter),
        ("wide_bevel", 3.5, LineJoin::Bevel),
        ("wide_round", 3.5, LineJoin::Round),
        ("wide_miter", 3.5, LineJoin::Miter),
    ] {
        let options = StrokeOptions::default()
            .with_accuracy(0.002)
            .with_min_sample_distance(0.001)
            .with_join(join);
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
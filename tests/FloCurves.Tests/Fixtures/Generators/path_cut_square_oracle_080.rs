use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    let square1 = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(5.0, 5.0))
        .line_to(Coord2(10.0, 5.0)).line_to(Coord2(10.0, 10.0))
        .line_to(Coord2(5.0, 10.0)).line_to(Coord2(5.0, 5.0)).build();
    let square2 = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(7.5, 7.5))
        .line_to(Coord2(15.0, 7.5)).line_to(Coord2(15.0, 15.0))
        .line_to(Coord2(7.5, 15.0)).line_to(Coord2(7.5, 7.5)).build();
    let result = path_cut::<SimpleBezierPath>(&vec![square1], &vec![square2], 0.01);
    let section = std::env::args().nth(1).expect("interior or exterior");
    let paths = match section.as_str() {
        "interior" => &result.interior_path,
        "exterior" => &result.exterior_path,
        _ => panic!("unknown section"),
    };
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
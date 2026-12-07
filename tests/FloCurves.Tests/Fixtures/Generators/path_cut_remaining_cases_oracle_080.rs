use flo_curves::*;
use flo_curves::bezier::path::*;

fn square(left: f64, top: f64, right: f64, bottom: f64) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, top))
        .line_to(Coord2(right, top)).line_to(Coord2(right, bottom))
        .line_to(Coord2(left, bottom)).line_to(Coord2(left, top)).build()
}

fn main() {
    let case = std::env::args().nth(1).expect("case: inside, outside, center");
    let section = std::env::args().nth(2).expect("section: interior or exterior");
    let subject = square(5.0, 5.0, 10.0, 10.0);
    let cutter = match case.as_str() {
        "inside" => square(2.0, 2.0, 15.0, 15.0),
        "center" => square(6.0, 6.0, 9.0, 9.0),
        "outside" => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(20.0, 20.0))
            .line_to(Coord2(15.0, 20.0)).line_to(Coord2(15.0, 15.0))
            .line_to(Coord2(20.0, 15.0)).line_to(Coord2(20.0, 20.0)).build(),
        _ => panic!("unknown case: {case}"),
    };
    let result = path_cut::<SimpleBezierPath>(&vec![subject], &vec![cutter], 0.01);
    let paths = match section.as_str() {
        "interior" => &result.interior_path,
        "exterior" => &result.exterior_path,
        _ => panic!("unknown section: {section}"),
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
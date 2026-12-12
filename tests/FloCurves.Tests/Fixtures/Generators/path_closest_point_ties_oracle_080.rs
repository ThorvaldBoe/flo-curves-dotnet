use flo_curves::*;
use flo_curves::bezier::path::*;

fn emit(name: &str, path: &SimpleBezierPath, query: Coord2) {
    let result = path_closest_point(path, &query);
    println!("{},{},{:.17},{:.17},{:.17},{:.17}", name, result.0, result.1, result.2, result.3.0, result.3.1);
}

fn main() {
    println!("case,curve_index,t,distance,x,y");
    let shared_vertex: SimpleBezierPath = BezierPathBuilder::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(1.0/3.0, 0.0), Coord2(2.0/3.0, 0.0)), Coord2(1.0, 0.0))
        .curve_to((Coord2(4.0/3.0, 0.0), Coord2(5.0/3.0, 0.0)), Coord2(2.0, 0.0))
        .build();
    emit("shared_vertex", &shared_vertex, Coord2(1.0, 1.0));

    let coincident_sections: SimpleBezierPath = BezierPathBuilder::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(1.0/3.0, 0.0), Coord2(2.0/3.0, 0.0)), Coord2(1.0, 0.0))
        .curve_to((Coord2(2.0/3.0, 0.0), Coord2(1.0/3.0, 0.0)), Coord2(0.0, 0.0))
        .build();
    emit("coincident_sections", &coincident_sections, Coord2(0.5, 1.0));
}
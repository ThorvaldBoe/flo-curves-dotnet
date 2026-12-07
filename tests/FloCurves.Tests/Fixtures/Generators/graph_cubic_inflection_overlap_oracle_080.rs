use flo_curves::*;
use flo_curves::bezier::path::*;

const PARAMETERS: [(f64, f64); 8] = [
    (-0.5, 1.5),
    (-0.4, 1.6),
    (-0.25, 1.25),
    (-0.6, 1.2),
    (1.5, -0.5),
    (1.6, -0.4),
    (1.25, -0.25),
    (1.5, -0.75),
];

fn curve_y(t: f64) -> f64 { t * t * t - t }
fn curve_dy(t: f64) -> f64 { 3.0 * t * t - 1.0 }

fn first_path() -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(1.0/3.0, -1.0/3.0), Coord2(2.0/3.0, -2.0/3.0)), Coord2(1.0, 0.0))
        .line_to(Coord2(1.0, 1.0)).line_to(Coord2(0.0, 1.0)).line_to(Coord2(0.0, 0.0)).build()
}

fn extended_path(start_t: f64, end_t: f64) -> SimpleBezierPath {
    let delta = end_t - start_t;
    let start_y = curve_y(start_t);
    let end_y = curve_y(end_t);
    let control1_y = start_y + delta / 3.0 * curve_dy(start_t);
    let control2_y = end_y - delta / 3.0 * curve_dy(end_t);

    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(start_t, start_y))
        .curve_to(
            (Coord2(start_t + delta / 3.0, control1_y),
             Coord2(start_t + 2.0 * delta / 3.0, control2_y)),
            Coord2(end_t, end_y))
        .line_to(Coord2(2.0, 5.0)).line_to(Coord2(-2.0, 5.0))
        .line_to(Coord2(start_t, start_y)).build()
}

fn emit(case_id: usize, start_t: f64, end_t: f64, graph: &GraphPath<Coord2, i32>) {
    println!("case,{case_id},{start_t:.17},{end_t:.17},{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1);
        }
    }
}

fn main() {
    let base = first_path();
    for (case_id, (start_t, end_t)) in PARAMETERS.iter().copied().enumerate() {
        let extension = extended_path(start_t, end_t);
        let graph = GraphPath::from_path(&base, 0)
            .collide(GraphPath::from_path(&extension, 1), 0.01);
        emit(case_id, start_t, end_t, &graph);
    }
}

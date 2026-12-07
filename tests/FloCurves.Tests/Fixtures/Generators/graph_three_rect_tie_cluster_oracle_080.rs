use flo_curves::*;
use flo_curves::bezier::path::*;

fn rectangle(left: f64, top: f64, right: f64, bottom: f64) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, bottom))
        .line_to(Coord2(left, top))
        .line_to(Coord2(right, top))
        .line_to(Coord2(right, bottom))
        .line_to(Coord2(left, bottom))
        .build()
}

fn emit(graph: &GraphPath<Coord2, i32>) {
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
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
    // All three paths have the same min-X, while their max-X and Y extents differ.
    // Their shared left boundary creates a multi-edge collision tie cluster.
    let first_path = rectangle(0.0, 4.0, 6.0, 0.0);
    let second_path = rectangle(0.0, 6.0, 4.0, 1.0);
    let third_path = rectangle(0.0, 5.0, 5.0, 2.0);
    let graph = GraphPath::from_path(&first_path, 10)
        .collide(GraphPath::from_path(&second_path, 20), 0.01)
        .collide(GraphPath::from_path(&third_path, 30), 0.01);
    emit(&graph);
}

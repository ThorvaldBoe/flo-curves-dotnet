use flo_curves::*;
use flo_curves::bezier::path::*;

fn line(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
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
    // Three distinct open line paths share the single interior point (0,0).
    let horizontal = line(Coord2(-4.0, 0.0), Coord2(4.0, 0.0));
    let vertical = line(Coord2(0.0, -4.0), Coord2(0.0, 4.0));
    let diagonal = line(Coord2(-4.0, -4.0), Coord2(4.0, 4.0));
    let graph = GraphPath::from_path(&horizontal, 11)
        .collide(GraphPath::from_path(&vertical, 22), 0.01)
        .collide(GraphPath::from_path(&diagonal, 33), 0.01);
    emit(&graph);
}

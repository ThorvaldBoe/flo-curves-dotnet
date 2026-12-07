use flo_curves::*;
use flo_curves::bezier::path::*;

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
    let opposite = std::env::args().nth(1).as_deref() == Some("opposite");
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 1.0))
        .line_to(Coord2(1.0, 5.0))
        .line_to(Coord2(5.0, 5.0))
        .line_to(Coord2(5.0, 1.0))
        .line_to(Coord2(1.0, 1.0))
        .build();
    let second = if opposite {
        BezierPathBuilder::<SimpleBezierPath>::start(Coord2(4.0, 0.0))
            .line_to(Coord2(4.0, 6.0))
            .line_to(Coord2(2.0, 6.0))
            .line_to(Coord2(2.0, 0.0))
            .line_to(Coord2(4.0, 0.0))
            .build()
    } else {
        BezierPathBuilder::<SimpleBezierPath>::start(Coord2(2.0, 0.0))
            .line_to(Coord2(2.0, 6.0))
            .line_to(Coord2(4.0, 6.0))
            .line_to(Coord2(4.0, 0.0))
            .line_to(Coord2(2.0, 0.0))
            .build()
    };
    let graph = GraphPath::from_path(&first, 1)
        .collide(GraphPath::from_path(&second, 2), 0.1);
    emit(&graph);
}

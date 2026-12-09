use flo_curves::*;
use flo_curves::bezier::path::*;

fn collide(reverse: bool) -> GraphPath<Coord2, i32> {
    let upper = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .line_to(Coord2(0.0, 0.0)).build();
    let lower = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 15.0))
        .line_to(Coord2(10.0, 15.0))
        .curve_to((Coord2(10.0, 5.0), Coord2(0.0, 5.0)), Coord2(0.0, 15.0)).build();
    let upper_graph = GraphPath::from_path(&upper, 1);
    let lower_graph = GraphPath::from_path(&lower, 2);
    if reverse { lower_graph.collide(upper_graph, 0.01) }
    else { upper_graph.collide(lower_graph, 0.01) }
}

fn main() {
    let reverse = std::env::args().nth(1).as_deref() == Some("reversed");
    let graph = collide(reverse);
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind());
        }
    }

    // Canonical indices follow `all_edge_refs()` order (point index, then
    // outgoing edge index), so the emitted link map is independent of the
    // private fields of GraphEdgeRef.
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
        let following_ref = graph.following_edge_ref(*edge_ref);
        let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref);
        match following_index {
            Some(index) => println!("following,{edge_index},{index}"),
            None => println!("following,{edge_index},none"),
        }
    }
}

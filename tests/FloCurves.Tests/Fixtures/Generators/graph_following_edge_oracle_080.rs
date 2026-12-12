use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    // The source normalizes this counter-clockwise input while retaining the
    // first point slot. This gives us both a forward edge and a reverse view
    // whose following edge crosses the loop's closing boundary.
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .line_to(Coord2(2.0, 0.0))
        .line_to(Coord2(2.0, 2.0))
        .line_to(Coord2(0.0, 2.0))
        .line_to(Coord2(0.0, 0.0))
        .build();
    let graph = GraphPath::from_path(&path, 7);

    let forward = graph.all_edge_refs().next().unwrap();
    emit("forward", &graph, forward);
    let reverse = GraphEdgeRef::from(graph.reverse_edges_for_point(0).next().unwrap());
    emit("reverse", &graph, reverse);
    emit("reverse_following", &graph, graph.following_edge_ref(reverse));
}

fn emit(label: &str, graph: &GraphPath<Coord2, i32>, edge_ref: GraphEdgeRef) {
    let edge = graph.get_edge(edge_ref);
    let start = edge.start_point();
    let end = edge.end_point();
    println!("edge,{label},{},{},{},{},{:.17},{:.17},{:.17},{:.17}",
        edge.is_reversed(), edge.start_point_index(), edge.end_point_index(), edge.label(),
        start.0, start.1, end.0, end.1);
}

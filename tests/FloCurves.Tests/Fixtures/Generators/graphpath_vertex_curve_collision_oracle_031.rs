use flo_curves::bezier::path::*;
use flo_curves::bezier::BezierCurve;
use flo_curves::geo::Coord2;

fn emit(graph: &GraphPath<Coord2, i32>) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    println!("counts,{},{}", graph.num_points(), edge_refs.len());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let edge_ref = GraphEdgeRef::from(&edge);
            let following_ref = graph.following_edge_ref(edge_ref);
            let following_slot = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_slot);
        }
    }
}

fn main() {
    let arch = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .line_to(Coord2(0.0, 0.0))
        .build();
    // The polygon crosses the arch at its existing corner (5, 7.5): one
    // incoming and one outgoing edge meet the interior of the cubic there.
    let polygon = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(2.0, 9.0))
        .line_to(Coord2(5.0, 7.5))
        .line_to(Coord2(8.0, 6.0))
        .line_to(Coord2(8.0, 12.0))
        .line_to(Coord2(2.0, 12.0))
        .line_to(Coord2(2.0, 9.0))
        .build();
    let arch_graph = GraphPath::from_path(&arch, 1);
    let polygon_graph = GraphPath::from_path(&polygon, 2);
    emit(&arch_graph.collide(polygon_graph, 0.01));
}

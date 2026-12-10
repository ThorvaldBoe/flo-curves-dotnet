use flo_curves::bezier::path::*;
use flo_curves::*;

fn emit(graph: &GraphPath<Coord2, i32>) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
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
    let case = std::env::args().nth(1).expect("case name");
    let (scale, separation, reverse) = match case.as_str() {
        "mid-crossing" => (1.0, 8.0, false),
        "mid-crossing-reversed" => (1.0, 8.0, true),
        "shallow-crossing" => (1.0, 14.5, false),
        "shallow-crossing-reversed" => (1.0, 14.5, true),
        "near-tangent" => (1.0, 14.99, false),
        "near-tangent-reversed" => (1.0, 14.99, true),
        "tangent" => (1.0, 15.0, false),
        "tangent-reversed" => (1.0, 15.0, true),
        "near-miss" => (1.0, 15.01, false),
        "near-miss-reversed" => (1.0, 15.01, true),
        "scaled-shallow-crossing" => (0.001, 14.5, false),
        "scaled-shallow-crossing-reversed" => (0.001, 14.5, true),
        _ => panic!("unknown case: {}", case),
    };
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0 * scale), Coord2(10.0 * scale, 10.0 * scale)), Coord2(10.0 * scale, 0.0))
        .build();
    let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, separation * scale))
        .curve_to((Coord2(0.0, (separation - 10.0) * scale), Coord2(10.0 * scale, (separation - 10.0) * scale)), Coord2(10.0 * scale, separation * scale))
        .build();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    let accuracy = 0.01 * scale;
    emit(&if reverse { second_graph.collide(first_graph, accuracy) }
         else { first_graph.collide(second_graph, accuracy) });
}

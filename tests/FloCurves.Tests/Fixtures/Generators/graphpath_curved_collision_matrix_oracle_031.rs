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
    let (scale, separation, reverse, offset_x, offset_y) = match case.as_str() {
        "mid-crossing" => (1.0, 8.0, false, 0.0, 0.0),
        "mid-crossing-reversed" => (1.0, 8.0, true, 0.0, 0.0),
        "mid-crossing-first-reversed" | "mid-crossing-second-reversed" | "mid-crossing-both-reversed" => (1.0, 8.0, false, 0.0, 0.0),
        "shallow-crossing" => (1.0, 14.5, false, 0.0, 0.0),
        "shallow-crossing-reversed" => (1.0, 14.5, true, 0.0, 0.0),
        "near-tangent" => (1.0, 14.99, false, 0.0, 0.0),
        "near-tangent-reversed" => (1.0, 14.99, true, 0.0, 0.0),
        "tangent" => (1.0, 15.0, false, 0.0, 0.0),
        "tangent-reversed" => (1.0, 15.0, true, 0.0, 0.0),
        "near-miss" => (1.0, 15.01, false, 0.0, 0.0),
        "near-miss-reversed" => (1.0, 15.01, true, 0.0, 0.0),
        "scaled-shallow-crossing" => (0.001, 14.5, false, 0.0, 0.0),
        "scaled-shallow-crossing-reversed" => (0.001, 14.5, true, 0.0, 0.0),
        "scaled-mid-crossing-0.1" => (0.1, 8.0, false, 0.0, 0.0),
        "scaled-mid-crossing-10" => (10.0, 8.0, false, 0.0, 0.0),
        "scaled-mid-crossing-1000" => (1000.0, 8.0, false, 0.0, 0.0),
        "translated-mid-crossing-1e6" => (1.0, 8.0, false, 1.0e6, -1.0e6),
        "translated-mid-crossing-1e8" => (1.0, 8.0, false, 1.0e8, -1.0e8),
        _ => panic!("unknown case: {}", case),
    };
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(offset_x, offset_y))
        .curve_to((Coord2(offset_x, offset_y + 10.0 * scale), Coord2(offset_x + 10.0 * scale, offset_y + 10.0 * scale)), Coord2(offset_x + 10.0 * scale, offset_y))
        .build();
    let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(offset_x, offset_y + separation * scale))
        .curve_to((Coord2(offset_x, offset_y + (separation - 10.0) * scale), Coord2(offset_x + 10.0 * scale, offset_y + (separation - 10.0) * scale)), Coord2(offset_x + 10.0 * scale, offset_y + separation * scale))
        .build();
    let reverse_first_path = case == "mid-crossing-first-reversed" || case == "mid-crossing-both-reversed";
    let reverse_second_path = case == "mid-crossing-second-reversed" || case == "mid-crossing-both-reversed";
    let first = if reverse_first_path { first.reversed::<SimpleBezierPath>() } else { first };
    let second = if reverse_second_path { second.reversed::<SimpleBezierPath>() } else { second };
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    let accuracy = 0.01 * scale;
    emit(&if reverse { second_graph.collide(first_graph, accuracy) }
         else { first_graph.collide(second_graph, accuracy) });
}

use flo_curves::bezier::path::{BezierPathBuilder, GraphEdgeRef, GraphPath, SimpleBezierPath};
use flo_curves::geo::Coord2;

fn encode(value: f64) -> String {
    format!("{:016X}", value.to_bits())
}

fn emit_case(name: &str, graph: &GraphPath<Coord2, i32>, ray: (Coord2, Coord2)) {
    let all_refs: Vec<GraphEdgeRef> = (0..graph.num_points())
        .flat_map(|point_index| graph.edges_for_point(point_index).map(|edge| edge.into()))
        .collect::<Vec<_>>();
    let hits = graph.ray_collisions(&ray);
    if hits.is_empty() {
        println!("{name},empty");
        return;
    }

    for (hit_index, (collision, curve_t, line_t, position)) in hits.iter().enumerate() {
        let edge_ref = collision.edge();
        let (edge_ordinal, reversed) = all_refs.iter().position(|candidate| *candidate == edge_ref)
            .map(|ordinal| (ordinal.to_string(), false))
            .unwrap_or_else(|| ("-1".to_string(), true));
        let kind = if collision.is_intersection() { "intersection" } else { "single" };
        println!("{name},{hit_index},{edge_ordinal},{reversed},{kind},{},{},{},{}",
            encode(*curve_t), encode(*line_t), encode(position.0), encode(position.1));
    }
}

fn main() {
    let arch = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 4.0), Coord2(4.0, 4.0)), Coord2(4.0, 0.0))
        .line_to(Coord2(0.0, 0.0)).build();
    emit_case("cubic_crossing", &GraphPath::from_path(&arch, 0),
        (Coord2(-1.0, 2.0), Coord2(5.0, 2.0)));

    let square = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 1.0))
        .line_to(Coord2(1.0, 5.0)).line_to(Coord2(5.0, 5.0))
        .line_to(Coord2(5.0, 1.0)).line_to(Coord2(1.0, 1.0)).build();
    emit_case("corner", &GraphPath::from_path(&square, 0),
        (Coord2(0.0, 0.0), Coord2(1.0, 1.0)));

    let tangent = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 1.0))
        .line_to(Coord2(1.0, 3.0))
        .curve_to((Coord2(3.0, 3.0), Coord2(3.0, 3.0)), Coord2(3.0, 2.0))
        .curve_to((Coord2(3.0, 1.0), Coord2(3.0, 1.0)), Coord2(1.0, 1.0)).build();
    emit_case("curved_tangent", &GraphPath::from_path(&tangent, 0),
        (Coord2(3.0, 0.0), Coord2(3.0, 1.0)));

    let crossing = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 1.0))
        .line_to(Coord2(5.0, 1.0)).line_to(Coord2(5.0, 5.0)).line_to(Coord2(2.0, 2.0))
        .line_to(Coord2(4.0, 2.0)).line_to(Coord2(1.0, 5.0)).line_to(Coord2(1.0, 1.0)).build();
    let mut graph = GraphPath::from_path(&crossing, 0);
    graph.self_collide(0.01);
    emit_case("self_cross_multi_hit", &graph, (Coord2(0.0, 3.0), Coord2(1.0, 3.0)));
}

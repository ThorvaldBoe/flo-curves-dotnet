use flo_curves::bezier::path::*;
use flo_curves::BezierCurve;
use flo_curves::geo::Coord2;

fn line(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn collide_graph(accuracy: f64) -> GraphPath<Coord2, i32> {
    GraphPath::from_path(&line(Coord2(0.0, 0.0), Coord2(4.0, 4.0)), 11)
        .collide(GraphPath::from_path(&line(Coord2(0.0, 4.0), Coord2(4.0, 0.0)), 22), accuracy)
}

fn self_collide_graph(accuracy: f64) -> GraphPath<Coord2, i32> {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .line_to(Coord2(4.0, 4.0))
        .line_to(Coord2(0.0, 4.0))
        .line_to(Coord2(4.0, 0.0))
        .build();
    let mut graph = GraphPath::from_path(&path, 33);
    graph.self_collide(accuracy);
    graph
}

fn dump(name: &str, graph: GraphPath<Coord2, i32>) {
    println!("case,{name}");
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let edge_ref = GraphEdgeRef::from(&edge);
            let following_ref = graph.following_edge_ref(edge_ref);
            let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
            let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_index);
        }
    }
}

fn main() {
    let cases: [(&str, f64); 6] = [
        ("positive", 0.01), ("negative", -0.01), ("zero", 0.0),
        ("nan", f64::NAN), ("positive_infinity", f64::INFINITY),
        ("negative_infinity", f64::NEG_INFINITY),
    ];
    for (name, accuracy) in cases {
        dump(&format!("collide_{name}"), collide_graph(accuracy));
    }
    for (name, accuracy) in cases {
        dump(&format!("self_{name}"), self_collide_graph(accuracy));
    }
}
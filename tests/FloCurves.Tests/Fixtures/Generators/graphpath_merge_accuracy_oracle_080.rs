use flo_curves::bezier::path::*;
use flo_curves::BezierCurve;
use flo_curves::geo::Coord2;

fn line(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn graph() -> GraphPath<Coord2, i32> {
    let paths = [
        (line(Coord2(0.0, 0.0), Coord2(4.0, 2.0)), 11),
        (line(Coord2(0.05, 0.0), Coord2(8.0, 2.0)), 22),
    ];
    GraphPath::from_merged_paths(paths.iter().map(|(path, label)| (path, *label)))
}

fn main() {
    let cases = [("positive", 0.1), ("negative", -0.1), ("zero", 0.0), ("nan", f64::NAN), ("positive_infinity", f64::INFINITY), ("negative_infinity", f64::NEG_INFINITY)];
    for (name, accuracy) in cases {
        let mut graph = graph();
        let changed = graph.combine_overlapping_points(accuracy);
        println!("case,{name},{accuracy},{changed}");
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
}
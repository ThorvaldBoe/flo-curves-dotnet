use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;

fn collide(reverse: bool) -> (GraphPath<Coord2, i32>, Vec<(f64, f64)>) {
    let arch = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .build();
    let line = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-1.0, 5.0))
        .line_to(Coord2(11.0, 5.0))
        .build();
    let arch_curve = path_to_curves::<_, Curve<_>>(&arch).next().unwrap();
    let line_curve = path_to_curves::<_, Curve<_>>(&line).next().unwrap();
    let hits = if reverse {
        curve_intersects_curve_clip(&line_curve, &arch_curve, 0.01)
    } else {
        curve_intersects_curve_clip(&arch_curve, &line_curve, 0.01)
    };
    let arch_graph = GraphPath::from_path(&arch, 1);
    let line_graph = GraphPath::from_path(&line, 2);
    let graph = if reverse { line_graph.collide(arch_graph, 0.01) }
        else { arch_graph.collide(line_graph, 0.01) };
    (graph, hits.into_iter().collect())
}

fn main() {
    let reverse = std::env::args().nth(1).as_deref() == Some("reversed");
    let (graph, hits) = collide(reverse);
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for (index, (curve_t, line_t)) in hits.iter().enumerate() {
        println!("hit,{index},{curve_t:.17},{line_t:.17}");
    }
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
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

    // Canonical indices follow all_edge_refs() order. Resolve successor refs
    // by equality so this oracle does not depend on GraphEdgeRef internals.
    for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
        let following_ref = graph.following_edge_ref(*edge_ref);
        let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref);
        match following_index {
            Some(index) => println!("following,{edge_index},{index}"),
            None => println!("following,{edge_index},none"),
        }
    }
}

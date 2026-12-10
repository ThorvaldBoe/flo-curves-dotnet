// Oracle: flo_curves tag 0.3.1, commit fccd933942532562557be2a61a706ebc0a1f1888.
// The pinned Cargo.toml resolves roots 0.0.6. Built from a disposable git archive;
// the upstream checkout was not modified. Each accuracy case was process-bounded.
use flo_curves::*;
use flo_curves::bezier::path::*;

fn rectangle(left: f64, top: f64, right: f64, bottom: f64, label: usize) -> GraphPath<Coord2, usize> {
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, top));
    builder = builder.line_to(Coord2(left, bottom));
    builder = builder.line_to(Coord2(right, bottom));
    builder = builder.line_to(Coord2(right, top));
    GraphPath::from_path(&builder.build(), label)
}

fn emit(case: &str, graph: &GraphPath<Coord2, usize>, changed: Option<bool>) {
    match changed {
        Some(value) => println!("case,{case},{value}"),
        None => println!("case,{case},-"),
    }
    println!("counts,{},{}", graph.num_points(), graph.all_edge_refs().count());
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:?},{:?}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let edge_ref = GraphEdgeRef::from(&edge);
            let following_ref = graph.following_edge_ref(edge_ref);
            let following_slot = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:?},{:?},{:?},{:?},{:?},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind(), following_slot);
        }
    }
}

fn main() {
    let only_case = std::env::args().nth(1);
    let accuracies = [
        ("positive", 0.1),
        ("negative", -0.1),
        ("zero", 0.0),
        ("nan", f64::NAN),
        ("positive_infinity", f64::INFINITY),
        ("negative_infinity", f64::NEG_INFINITY),
    ];

    for (name, accuracy) in accuracies {
        let case = format!("combine_{name}");
        if only_case.as_deref().is_some_and(|only| only != case) { continue; }
        let mut graph = rectangle(1.25, 2.25, 3.25, 4.25, 1)
            .merge(rectangle(10.25, 12.25, 12.25, 14.25, 2));
        let changed = graph.combine_overlapping_points(accuracy);
        emit(&case, &graph, Some(changed));
    }

    for (name, accuracy) in accuracies {
        let case = format!("combine_near_{name}");
        if only_case.as_deref().is_some_and(|only| only != case) { continue; }
        let mut graph = rectangle(1.25, 2.25, 3.25, 4.25, 1)
            .merge(rectangle(3.29, 4.29, 5.29, 6.29, 2));
        let changed = graph.combine_overlapping_points(accuracy);
        emit(&case, &graph, Some(changed));
    }

    for (name, accuracy) in accuracies {
        let case = format!("collide_{name}");
        if only_case.as_deref().is_some_and(|only| only != case) { continue; }
        let graph = rectangle(1.25, 2.25, 3.25, 4.25, 1)
            .collide(rectangle(10.25, 12.25, 12.25, 14.25, 2), accuracy);
        emit(&case, &graph, None);
    }

    for (name, accuracy) in accuracies {
        let case = format!("collide_cross_{name}");
        if only_case.as_deref().is_some_and(|only| only != case) { continue; }
        let graph = rectangle(1.0, 1.0, 5.0, 5.0, 1)
            .collide(rectangle(4.0, 4.0, 9.0, 9.0, 2), accuracy);
        emit(&case, &graph, None);
    }

    for (name, accuracy) in accuracies {
        let case = format!("self_{name}");
        if only_case.as_deref().is_some_and(|only| only != case) { continue; }
        let mut graph = rectangle(1.25, 2.25, 3.25, 4.25, 1);
        graph.self_collide(accuracy);
        emit(&case, &graph, None);
    }
}

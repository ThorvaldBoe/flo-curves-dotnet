use flo_curves::{BezierCurve, Coord2};
use flo_curves::bezier::path::*;

#[derive(Clone, Copy)]
struct PathSpec {
    start: Coord2,
    first: Coord2,
    second: Coord2,
    label: i32,
}

fn closed_path(spec: PathSpec) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(spec.start)
        .line_to(spec.first)
        .line_to(spec.second)
        .line_to(spec.start)
        .build()
}

fn multi_group_paths() -> Vec<PathSpec> {
    vec![
        PathSpec { start: Coord2(0.0, 0.0), first: Coord2(3.0, 0.0), second: Coord2(0.0, 3.0), label: 11 },
        PathSpec { start: Coord2(10.0, 0.0), first: Coord2(13.0, 0.0), second: Coord2(10.0, 3.0), label: 22 },
        PathSpec { start: Coord2(0.04, 0.03), first: Coord2(-3.0, 0.0), second: Coord2(0.0, -3.0), label: 33 },
        PathSpec { start: Coord2(10.04, 0.03), first: Coord2(7.0, 0.0), second: Coord2(10.0, -3.0), label: 44 },
    ]
}

fn boundary_paths(distance: f64) -> Vec<PathSpec> {
    vec![
        PathSpec { start: Coord2(0.0, 0.0), first: Coord2(2.0, 0.0), second: Coord2(0.0, 2.0), label: 51 },
        PathSpec { start: Coord2(distance, 0.0), first: Coord2(4.0, 0.0), second: Coord2(distance, 2.0), label: 52 },
    ]
}

fn scenarios() -> Vec<(&'static str, Vec<PathSpec>)> {
    let groups = multi_group_paths();
    vec![
        ("groups-interleaved", groups.clone()),
        ("groups-reversed", groups.into_iter().rev().collect()),
        ("exact-accuracy-boundary", boundary_paths(0.1)),
        ("just-inside-accuracy", boundary_paths(0.099999)),
    ]
}

fn main() {
    for (case_id, specs) in scenarios() {
        let paths = specs.iter().map(|spec| (closed_path(*spec), spec.label)).collect::<Vec<_>>();
        let mut graph = GraphPath::from_merged_paths(paths.iter().map(|(path, label)| (path, *label)));
        let changed = graph.combine_overlapping_points(0.1);

        println!("case,{case_id}");
        for spec in &specs {
            println!("path,{case_id},{},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                spec.label, spec.start.0, spec.start.1, spec.first.0, spec.first.1, spec.second.0, spec.second.1);
        }
        println!("changed,{case_id},{changed}");
        println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
        for point_index in 0..graph.num_points() {
            let point = graph.point_position(point_index);
            println!("point,{case_id},{point_index},{:.17},{:.17}", point.0, point.1);
            for edge in graph.edges_for_point(point_index) {
                let (control1, control2) = edge.control_points();
                println!("edge,{case_id},{},{},{},{:.17},{:.17},{:.17},{:.17}",
                    edge.start_point_index(), edge.end_point_index(), edge.label(),
                    control1.0, control1.1, control2.0, control2.1);
            }
        }

        let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
        for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
            let following_ref = graph.following_edge_ref(*edge_ref);
            let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref);
            match following_index {
                Some(index) => println!("following,{case_id},{edge_index},{index}"),
                None => println!("following,{case_id},{edge_index},none"),
            }
        }
        for (edge_index, edge) in graph.all_edges().enumerate() {
            println!("kind,{case_id},{edge_index},{:?}", edge.kind());
        }
    }
}

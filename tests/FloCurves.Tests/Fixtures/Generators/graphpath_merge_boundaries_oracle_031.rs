use flo_curves::Coord2;
use flo_curves::BezierCurve;
use flo_curves::bezier::path::*;

#[derive(Clone, Copy)]
struct PathSpec {
    start: Coord2,
    end: Coord2,
    label: i32,
}

fn path(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn scenarios() -> Vec<(&'static str, Vec<PathSpec>)> {
    let straddle = vec![
        PathSpec { start: Coord2(0.049, 0.0), end: Coord2(3.0, 2.0), label: 11 },
        PathSpec { start: Coord2(0.051, 0.0), end: Coord2(6.0, 2.0), label: 22 },
        PathSpec { start: Coord2(-0.049, 10.0), end: Coord2(-3.0, 12.0), label: 33 },
        PathSpec { start: Coord2(-0.051, 10.0), end: Coord2(-6.0, 12.0), label: 44 },
    ];
    let ties_interleaved = vec![
        PathSpec { start: Coord2(0.05, 0.0), end: Coord2(3.0, 2.0), label: 11 },
        PathSpec { start: Coord2(-0.05, 10.0), end: Coord2(-3.0, 12.0), label: 33 },
        PathSpec { start: Coord2(0.051, 0.0), end: Coord2(6.0, 2.0), label: 22 },
        PathSpec { start: Coord2(-0.051, 10.0), end: Coord2(-6.0, 12.0), label: 44 },
    ];
    let ties_reversed = ties_interleaved.iter().rev().copied().collect();
    vec![
        ("straddle", straddle),
        ("ties-interleaved", ties_interleaved),
        ("ties-reversed", ties_reversed),
    ]
}

fn main() {
    let scenario_name = std::env::args().nth(1).expect("scenario name required");
    let (_, specs) = scenarios().into_iter()
        .find(|(name, _)| *name == scenario_name)
        .expect("unknown scenario");
    let paths = specs.iter().map(|spec| (path(spec.start, spec.end), spec.label)).collect::<Vec<_>>();
    let mut graph = GraphPath::from_merged_paths(paths.iter().map(|(path, label)| (path, *label)));
    let changed = graph.combine_overlapping_points(0.1);

    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    println!("changed,{changed}");
    print!("input");
    for spec in &specs {
        print!(",{:.17},{:.17},{:.17},{:.17},{}",
            spec.start.0, spec.start.1, spec.end.0, spec.end.1, spec.label);
    }
    println!();
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let edge_ref = GraphEdgeRef::from(&edge);
            let following_ref = graph.following_edge_ref(edge_ref);
            let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_index);
        }
    }
}

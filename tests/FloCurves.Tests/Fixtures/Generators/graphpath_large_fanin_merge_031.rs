use flo_curves::bezier::path::*;
use flo_curves::{BezierCurve, Coord2};

fn path(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn emit(graph: &GraphPath<Coord2, i32>) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let following_ref = graph.following_edge_ref(GraphEdgeRef::from(&edge));
            let following_slot = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_slot);
        }
    }
}

fn main() {
    let accuracy = 0.1;
    let starts = [
        Coord2(0.025, 0.010), Coord2(-0.040, 0.020), Coord2(0.005, -0.030),
        Coord2(0.020, 0.035), Coord2(-0.010, 0.010), Coord2(-0.025, -0.015),
        Coord2(0.040, 0.030), Coord2(-0.035, 0.040), Coord2(0.015, -0.010),
        Coord2(0.000, -0.040), Coord2(-0.015, 0.045), Coord2(0.032, -0.028),
        Coord2(10.000, 0.000), Coord2(10.075, 0.000), Coord2(10.150, 0.000),
        Coord2(10.225, 0.000), Coord2(10.300, 0.000),
    ];
    let labels = (101..=117).collect::<Vec<i32>>();
    let paths = starts.iter().enumerate().map(|(index, start)| {
        path(*start, Coord2(20.0 + index as f64, 7.0 + index as f64 * 0.25))
    }).collect::<Vec<_>>();
    print!("input,{accuracy}");
    for ((start, end), label) in paths.iter().map(|path| (path.0, path.1.last().unwrap().2)).zip(labels.iter()) {
        print!(",{:.17},{:.17},{:.17},{:.17},{label}", start.0, start.1, end.0, end.1);
    }
    println!();

    let references = paths.iter().zip(labels.iter().copied()).collect::<Vec<_>>();
    let mut graph = GraphPath::from_merged_paths(references);
    println!("changed,{}", graph.combine_overlapping_points(accuracy));
    emit(&graph);
}

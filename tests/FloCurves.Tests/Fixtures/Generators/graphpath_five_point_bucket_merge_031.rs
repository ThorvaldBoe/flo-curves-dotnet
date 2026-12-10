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
    let paths = [
        path(Coord2(0.004, 0.006), Coord2(2.0, 2.0)),
        path(Coord2(0.012, 0.023), Coord2(3.0, 2.0)),
        path(Coord2(-0.019, 0.031), Coord2(4.0, 2.0)),
        path(Coord2(0.037, -0.016), Coord2(5.0, 2.0)),
        path(Coord2(-0.041, -0.038), Coord2(6.0, 2.0)),
        path(Coord2(10.004, 0.006), Coord2(12.0, 2.0)),
        path(Coord2(10.012, 0.023), Coord2(13.0, 2.0)),
        path(Coord2(9.981, 0.031), Coord2(14.0, 2.0)),
        path(Coord2(10.037, -0.016), Coord2(15.0, 2.0)),
        path(Coord2(9.959, -0.038), Coord2(16.0, 2.0)),
    ];
    let labels = [11, 12, 13, 14, 15, 16, 17, 18, 19, 20];
    print!("input,{accuracy}");
    for ((start, end), label) in paths.iter().map(|path| (path.0, path.1.last().unwrap().2)).zip(labels) {
        print!(",{:.17},{:.17},{:.17},{:.17},{label}", start.0, start.1, end.0, end.1);
    }
    println!();

    let references = paths.iter().zip(labels).collect::<Vec<_>>();
    let mut graph = GraphPath::from_merged_paths(references);
    println!("changed,{}", graph.combine_overlapping_points(accuracy));
    emit(&graph);
}

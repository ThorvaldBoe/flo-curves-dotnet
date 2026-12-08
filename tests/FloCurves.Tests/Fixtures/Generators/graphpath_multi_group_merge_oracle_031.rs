use flo_curves::Coord2;
use flo_curves::BezierCurve;
use flo_curves::bezier::path::*;

fn path(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn emit(graph: &GraphPath<Coord2, i32>) {
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1);
        }
    }
}

fn main() {
    let p0 = path(Coord2(0.01, 0.01), Coord2(2.0, 1.0));
    let p1 = path(Coord2(10.01, 0.01), Coord2(12.0, 1.0));
    let p2 = path(Coord2(0.02, 0.02), Coord2(-2.0, 1.0));
    let p3 = path(Coord2(10.02, 0.02), Coord2(8.0, 1.0));
    let mut graph = GraphPath::from_merged_paths([(&p0, 11), (&p1, 22), (&p2, 33), (&p3, 44)]);
    graph.combine_overlapping_points(0.1);
    emit(&graph);
}
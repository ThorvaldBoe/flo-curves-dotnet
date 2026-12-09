use flo_curves::*;
use flo_curves::bezier::path::*;

fn collide(reverse: bool) -> GraphPath<Coord2, i32> {
    let arch = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .line_to(Coord2(0.0, 0.0))
        .build();
    let rectangle = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(4.0, 7.5))
        .line_to(Coord2(6.0, 7.5))
        .line_to(Coord2(6.0, 8.5))
        .line_to(Coord2(4.0, 8.5))
        .line_to(Coord2(4.0, 7.5))
        .build();
    let arch_graph = GraphPath::from_path(&arch, 1);
    let rectangle_graph = GraphPath::from_path(&rectangle, 2);
    if reverse { rectangle_graph.collide(arch_graph, 0.01) }
    else { arch_graph.collide(rectangle_graph, 0.01) }
}

fn main() {
    let reverse = std::env::args().nth(1).as_deref() == Some("reversed");
    let graph = collide(reverse);
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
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
}

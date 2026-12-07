use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(1.0/3.0, 0.0), Coord2(2.0/3.0, 0.0)), Coord2(1.0, 1.0))
        .line_to(Coord2(0.0, 1.0)).line_to(Coord2(0.0, 0.0)).build();
    let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.6, 4.096))
        .curve_to((Coord2(14.0/15.0, -1.024), Coord2(4.0/15.0, 0.256)), Coord2(-0.4, -0.064))
        .line_to(Coord2(-2.0, 5.0)).line_to(Coord2(2.0, 5.0)).line_to(Coord2(1.6, 4.096)).build();
    let first_graph = GraphPath::from_path(&first, 0);
    let second_graph = GraphPath::from_path(&second, 1);
    let graph = first_graph.collide(second_graph, 0.01);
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

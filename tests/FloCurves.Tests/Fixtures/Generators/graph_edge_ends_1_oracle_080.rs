use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    let rectangle1 = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 4.0))
        .line_to(Coord2(5.0, 4.0)).line_to(Coord2(5.0, 8.0))
        .line_to(Coord2(1.0, 8.0)).line_to(Coord2(1.0, 4.0)).build();
    let rectangle2 = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(5.0, 1.0))
        .line_to(Coord2(9.0, 1.0)).line_to(Coord2(9.0, 5.0))
        .line_to(Coord2(5.0, 5.0)).line_to(Coord2(5.0, 1.0)).build();
    let first = GraphPath::from_path(&rectangle1, 0);
    let second = GraphPath::from_path(&rectangle2, 1);
    let graph = first.collide(second, 0.1);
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

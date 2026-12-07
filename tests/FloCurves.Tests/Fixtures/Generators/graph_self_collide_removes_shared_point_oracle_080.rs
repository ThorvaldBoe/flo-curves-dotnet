use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    let orientation: usize = std::env::args().nth(1).unwrap().parse().unwrap();
    let builder = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 1.0))
        .line_to(Coord2(1.0, 5.0))
        .line_to(Coord2(3.0, 3.0));
    let path = if orientation == 1 {
        builder
            .line_to(Coord2(5.0, 5.0))
            .line_to(Coord2(5.0, 1.0))
            .line_to(Coord2(3.0, 3.0))
            .line_to(Coord2(1.0, 1.0))
            .build()
    } else {
        builder
            .line_to(Coord2(5.0, 1.0))
            .line_to(Coord2(5.0, 5.0))
            .line_to(Coord2(3.0, 3.0))
            .line_to(Coord2(1.0, 1.0))
            .build()
    };
    let mut graph = GraphPath::from_path(&path, 0);
    graph.self_collide(0.01);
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
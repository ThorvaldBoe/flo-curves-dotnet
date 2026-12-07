use flo_curves::*;
use flo_curves::bezier::path::*;

fn main() {
    let case_index: usize = std::env::args().nth(1).expect("case 0 or 1").parse().unwrap();
    let points = if case_index == 0 {
        vec![Coord2(1.0,1.0), Coord2(1.0,5.0), Coord2(3.0,3.0), Coord2(5.0,5.0), Coord2(5.0,1.0), Coord2(3.0,3.0), Coord2(1.0,1.0)]
    } else {
        vec![Coord2(1.0,1.0), Coord2(1.0,5.0), Coord2(3.0,3.0), Coord2(5.0,1.0), Coord2(5.0,5.0), Coord2(3.0,3.0), Coord2(1.0,1.0)]
    };
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(points[0]);
    for point in &points[1..] { builder = builder.line_to(*point); }
    let path = builder.build();
    let mut graph = GraphPath::from_path(&path, 1);
    graph.self_collide(0.01);
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17}", edge.start_point_index(), edge.end_point_index(), edge.label(), control1.0, control1.1, control2.0, control2.1);
        }
    }
}
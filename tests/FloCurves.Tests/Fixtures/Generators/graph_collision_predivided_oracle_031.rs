use flo_curves::*;
use flo_curves::bezier::path::*;

fn polygon(points: &[Coord2]) -> SimpleBezierPath {
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(points[0]);
    for point in &points[1..] { builder = builder.line_to(*point); }
    builder.build()
}

fn main() {
    let case_index: usize = std::env::args().nth(1).expect("case 0, 1, or 2").parse().unwrap();
    let first_has_vertex = case_index != 2;
    let second_has_vertex = case_index != 1;
    let first_points = if first_has_vertex {
        vec![Coord2(1.0,1.0), Coord2(1.0,5.0), Coord2(5.0,5.0), Coord2(5.0,1.0), Coord2(2.0,1.0), Coord2(1.0,1.0)]
    } else {
        vec![Coord2(1.0,1.0), Coord2(1.0,5.0), Coord2(5.0,5.0), Coord2(5.0,1.0), Coord2(1.0,1.0)]
    };
    let second_points = if second_has_vertex {
        vec![Coord2(4.0,0.0), Coord2(4.0,6.0), Coord2(2.0,6.0), Coord2(2.0,1.0), Coord2(2.0,0.0), Coord2(4.0,0.0)]
    } else {
        vec![Coord2(4.0,0.0), Coord2(4.0,6.0), Coord2(2.0,6.0), Coord2(2.0,0.0), Coord2(4.0,0.0)]
    };
    let accuracy = if case_index == 2 { 0.02 } else { 0.05 };
    let graph = GraphPath::from_path(&polygon(&first_points), 1)
        .collide(GraphPath::from_path(&polygon(&second_points), 2), accuracy);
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
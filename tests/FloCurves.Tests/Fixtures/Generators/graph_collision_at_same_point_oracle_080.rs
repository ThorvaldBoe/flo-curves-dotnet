use flo_curves::*;
use flo_curves::bezier::path::*;

fn polygon(points: &[Coord2]) -> SimpleBezierPath {
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(points[0]);
    for point in points.iter().skip(1) {
        builder = builder.line_to(*point);
    }
    builder.build()
}

fn main() {
    let mode = std::env::args().nth(1).unwrap_or_else(|| "both".to_string());
    let first_is_split = mode != "tgt";
    let second_is_split = mode != "src";
    let mut first_points = vec![Coord2(1.0, 1.0), Coord2(1.0, 5.0), Coord2(5.0, 5.0), Coord2(5.0, 1.0)];
    if first_is_split { first_points.push(Coord2(2.0, 1.0)); }
    first_points.push(Coord2(1.0, 1.0));
    let mut second_points = vec![Coord2(4.0, 0.0), Coord2(4.0, 6.0), Coord2(2.0, 6.0)];
    if second_is_split { second_points.push(Coord2(2.0, 1.0)); }
    second_points.extend([Coord2(2.0, 0.0), Coord2(4.0, 0.0)]);
    let rectangle1 = polygon(&first_points);
    let rectangle2 = polygon(&second_points);
    let first = GraphPath::from_path(&rectangle1, 1);
    let second = GraphPath::from_path(&rectangle2, 2);
    let accuracy = if mode == "tgt" { 0.02 } else { 0.05 };
    let graph = first.collide(second, accuracy);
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

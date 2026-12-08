use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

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

fn cubic_line(reverse: bool) -> GraphPath<Coord2, i32> {
    let cubic = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .build();
    let line = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 5.0))
        .line_to(Coord2(10.0, 5.0))
        .build();
    let cubic_graph = GraphPath::from_path(&cubic, 1);
    let line_graph = GraphPath::from_path(&line, 2);
    if reverse { line_graph.collide(cubic_graph, 0.01) }
    else { cubic_graph.collide(line_graph, 0.01) }
}

fn tangent_circles() -> GraphPath<Coord2, i32> {
    let first = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let second = Circle::new(Coord2(13.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    GraphPath::from_path(&first, 1).collide(GraphPath::from_path(&second, 2), 0.01)
}

fn coincident_circles() -> GraphPath<Coord2, i32> {
    let first = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let second = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    GraphPath::from_path(&first, 1).collide(GraphPath::from_path(&second, 2), 0.01)
}

fn main() {
    let case = std::env::args().nth(1).expect("case name");
    let graph = match case.as_str() {
        "cubic-line" => cubic_line(false),
        "cubic-line-reversed" => cubic_line(true),
        "tangent-circles" => tangent_circles(),
        "coincident-circles" => coincident_circles(),
        _ => panic!("unknown case"),
    };
    emit(&graph);
}

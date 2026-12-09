use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn emit(graph: &GraphPath<Coord2, i32>) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let edge_ref = GraphEdgeRef::from(&edge);
            let following_ref = graph.following_edge_ref(edge_ref);
            let following_slot = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_slot);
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

fn cubic_line_tangent(reverse: bool) -> GraphPath<Coord2, i32> {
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

fn cubic_cubic_crossing(reverse: bool) -> GraphPath<Coord2, i32> {
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 4.0), Coord2(4.0, 4.0)), Coord2(4.0, 0.0))
        .build();
    let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 2.0))
        .curve_to((Coord2(0.0, -2.0), Coord2(4.0, -2.0)), Coord2(4.0, 2.0))
        .build();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    if reverse { second_graph.collide(first_graph, 0.01) }
    else { first_graph.collide(second_graph, 0.01) }
}

fn cubic_cubic_interior_crossing(reverse: bool) -> GraphPath<Coord2, i32> {
    let first = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .build();
    let second = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, -2.0))
        .curve_to((Coord2(0.0, 8.0), Coord2(10.0, 8.0)), Coord2(10.0, 2.0))
        .build();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    if reverse { second_graph.collide(first_graph, 0.01) }
    else { first_graph.collide(second_graph, 0.01) }
}

fn cubic_cubic_tangent(reverse: bool) -> GraphPath<Coord2, i32> {
    let upper = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0))
        .line_to(Coord2(0.0, 0.0))
        .build();
    let lower = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 15.0))
        .line_to(Coord2(10.0, 15.0))
        .curve_to((Coord2(10.0, 5.0), Coord2(0.0, 5.0)), Coord2(0.0, 15.0))
        .build();
    let upper_graph = GraphPath::from_path(&upper, 1);
    let lower_graph = GraphPath::from_path(&lower, 2);
    if reverse { lower_graph.collide(upper_graph, 0.01) }
    else { upper_graph.collide(lower_graph, 0.01) }
}

fn tangent_circles(reverse: bool) -> GraphPath<Coord2, i32> {
    let first = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let second = Circle::new(Coord2(13.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    if reverse { second_graph.collide(first_graph, 0.01) }
    else { first_graph.collide(second_graph, 0.01) }
}

fn coincident_circles(reverse: bool) -> GraphPath<Coord2, i32> {
    let first = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let second = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    if reverse { second_graph.collide(first_graph, 0.01) }
    else { first_graph.collide(second_graph, 0.01) }
}

fn overlapping_circles(reverse: bool) -> GraphPath<Coord2, i32> {
    let first = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let second = Circle::new(Coord2(12.9, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let first_graph = GraphPath::from_path(&first, 1);
    let second_graph = GraphPath::from_path(&second, 2);
    if reverse { second_graph.collide(first_graph, 0.01) }
    else { first_graph.collide(second_graph, 0.01) }
}

fn main() {
    let case = std::env::args().nth(1).expect("case name");
    let graph = match case.as_str() {
        "cubic-line" => cubic_line(false),
        "cubic-line-reversed" => cubic_line(true),
        "cubic-line-tangent" => cubic_line_tangent(false),
        "cubic-line-tangent-reversed" => cubic_line_tangent(true),
        "cubic-cubic-crossing" => cubic_cubic_crossing(false),
        "cubic-cubic-crossing-reversed" => cubic_cubic_crossing(true),
        "cubic-cubic-interior-crossing" => cubic_cubic_interior_crossing(false),
        "cubic-cubic-interior-crossing-reversed" => cubic_cubic_interior_crossing(true),
        "cubic-cubic-tangent" => cubic_cubic_tangent(false),
        "cubic-cubic-tangent-reversed" => cubic_cubic_tangent(true),
        "tangent-circles" => tangent_circles(false),
        "tangent-circles-reversed" => tangent_circles(true),
        "coincident-circles" => coincident_circles(false),
        "coincident-circles-reversed" => coincident_circles(true),
        "overlapping-circles-reversed" => overlapping_circles(true),
        _ => panic!("unknown case"),
    };
    emit(&graph);
}

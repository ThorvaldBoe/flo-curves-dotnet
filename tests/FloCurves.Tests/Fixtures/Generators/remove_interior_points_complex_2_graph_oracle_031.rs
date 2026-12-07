use flo_curves::*;
use flo_curves::bezier::path::*;
use std::fs;

fn parse_number(value: &str) -> f64 {
    value.parse().expect("valid fixture number")
}

fn load_path(fixture_path: &str) -> SimpleBezierPath {
    let contents = fs::read_to_string(fixture_path).expect("read input fixture");
    let start_row = contents.lines().find(|line| line.starts_with("input_start,"))
        .expect("input start row");
    let start_fields = start_row.split(',').collect::<Vec<_>>();
    let start = Coord2(parse_number(start_fields[1]), parse_number(start_fields[2]));
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(start);

    for line in contents.lines().filter(|line| line.starts_with("input,")) {
        let fields = line.split(',').collect::<Vec<_>>();
        let values = fields[2..].iter().map(|value| parse_number(value)).collect::<Vec<_>>();
        builder = builder.curve_to(
            (Coord2(values[2], values[3]), Coord2(values[4], values[5])),
            Coord2(values[6], values[7]));
    }

    builder.build()
}

fn emit_graph(graph: &GraphPath<Coord2, PathLabel>) {
    for index in 0..graph.num_points() {
        let point = graph.point_position(index);
        println!("point,{index},{:.17},{:.17}", point.0, point.1);
    }

    for (index, edge) in graph.all_edges().enumerate() {
        let controls = edge.control_points();
        let edge_ref: GraphEdgeRef = (&edge).into();
        let following = graph.get_edge(graph.following_edge_ref(edge_ref));
        let following_controls = following.control_points();
        let label = edge.label();
        println!("edge,{index},{},{},{:.17},{:.17},{:.17},{:.17},{},{:?},{:?},{},{},{:.17},{:.17},{:.17},{:.17}",
            edge.start_point_index(), edge.end_point_index(),
            controls.0.0, controls.0.1, controls.1.0, controls.1.1,
            label.0, label.1, edge.kind(),
            following.start_point_index(), following.end_point_index(),
            following_controls.0.0, following_controls.0.1,
            following_controls.1.0, following_controls.1.1);
    }
}

fn main() {
    let fixture_path = std::env::args().nth(1).expect("input fixture path");
    let path = load_path(&fixture_path);
    let mut graph = GraphPath::from_path(&path, PathLabel(0, PathDirection::Clockwise));
    graph.self_collide(0.01);
    graph.set_exterior_by_removing_interior_points();

    emit_graph(&graph);
}

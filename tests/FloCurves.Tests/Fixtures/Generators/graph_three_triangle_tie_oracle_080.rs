use flo_curves::*;
use flo_curves::bezier::path::*;

fn triangle(v: Coord2, n: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-4.0 * v.0, -4.0 * v.1))
        .line_to(Coord2(4.0 * v.0, 4.0 * v.1))
        .line_to(Coord2(4.0 * n.0, 4.0 * n.1))
        .line_to(Coord2(-4.0 * v.0, -4.0 * v.1))
        .build()
}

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

fn main() {
    let directions = [
        (Coord2(1.0, 0.0), Coord2(0.0, 1.0)),
        (Coord2(0.5, 0.8660254037844386), Coord2(-0.8660254037844386, 0.5)),
        (Coord2(-0.5, 0.8660254037844386), Coord2(-0.8660254037844386, -0.5)),
    ];
    let args: Vec<usize> = std::env::args().skip(1).map(|arg| arg.parse().unwrap()).collect();
    assert_eq!(args.len(), 3);
    let labels = [11, 22, 33];
    let first = args[0];
    let second = args[1];
    let third = args[2];
    let (v, n) = directions[first];
    let first_path = triangle(v, n);
    let (v, n) = directions[second];
    let second_path = triangle(v, n);
    let (v, n) = directions[third];
    let third_path = triangle(v, n);
    let graph = GraphPath::from_path(&first_path, labels[first])
        .collide(GraphPath::from_path(&second_path, labels[second]), 0.01)
        .collide(GraphPath::from_path(&third_path, labels[third]), 0.01);
    emit(&graph);
}

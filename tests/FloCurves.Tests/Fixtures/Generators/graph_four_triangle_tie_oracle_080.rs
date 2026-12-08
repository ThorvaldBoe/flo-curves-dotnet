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
        (Coord2(0.7071067811865476, 0.7071067811865476),
         Coord2(-0.7071067811865476, 0.7071067811865476)),
        (Coord2(0.0, 1.0), Coord2(-1.0, 0.0)),
        (Coord2(-0.7071067811865476, 0.7071067811865476),
         Coord2(-0.7071067811865476, -0.7071067811865476)),
    ];
    let args: Vec<usize> = std::env::args().skip(1).map(|arg| arg.parse().unwrap()).collect();
    assert_eq!(args.len(), 4);
    assert_eq!(args.iter().copied().collect::<std::collections::HashSet<_>>().len(), 4);
    let labels = [11, 22, 33, 44];
    let mut graph = GraphPath::from_path(&triangle(directions[args[0]].0, directions[args[0]].1), labels[args[0]]);
    for path_index in args.iter().copied().skip(1) {
        graph = graph.collide(
            GraphPath::from_path(&triangle(directions[path_index].0, directions[path_index].1), labels[path_index]),
            0.01,
        );
    }
    emit(&graph);
}

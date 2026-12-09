use flo_curves::*;
use flo_curves::bezier::path::*;

fn direction(index: usize) -> (Coord2, Coord2) {
    let (vx, vy) = match index {
        0 => (1.0, 0.0),
        1 => (0.8090169943749475, 0.5877852522924731),
        2 => (0.30901699437494745, 0.9510565162951535),
        3 => (-0.30901699437494734, 0.9510565162951536),
        4 => (-0.8090169943749473, 0.5877852522924732),
        _ => panic!("triangle index out of range"),
    };
    (Coord2(vx, vy), Coord2(-vy, vx))
}

fn triangle(index: usize) -> SimpleBezierPath {
    let (v, n) = direction(index);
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
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind());
        }
    }
}

fn main() {
    let order: Vec<usize> = std::env::args().skip(1).map(|arg| arg.parse().unwrap()).collect();
    assert_eq!(order.len(), 5);
    assert_eq!(order.iter().copied().collect::<std::collections::HashSet<_>>().len(), 5);
    assert!(order.iter().all(|index| *index < 5));

    let labels = [11, 22, 33, 44, 55];
    let mut graph = GraphPath::from_path(&triangle(order[0]), labels[order[0]]);
    for index in order.iter().copied().skip(1) {
        graph = graph.collide(GraphPath::from_path(&triangle(index), labels[index]), 0.01);
    }
    emit(&graph);
}

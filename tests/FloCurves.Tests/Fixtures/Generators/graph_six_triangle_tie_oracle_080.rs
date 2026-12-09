use flo_curves::*;
use flo_curves::bezier::path::*;

fn direction(index: usize) -> (Coord2, Coord2) {
    let (vx, vy) = match index {
        0 => (1.0, 0.0),
        1 => (0.8660254037844387, 0.5),
        2 => (0.5, 0.8660254037844386),
        3 => (0.0, 1.0),
        4 => (-0.5, 0.8660254037844387),
        5 => (-0.8660254037844386, 0.5),
        _ => panic!("triangle index out of range"),
    };
    (Coord2(vx, vy), Coord2(-vy, vx))
}

fn triangle(index: usize) -> SimpleBezierPath {
    let (v, n) = direction(index);
    let start = Coord2(-4.0 * v.0, -4.0 * v.1);
    BezierPathBuilder::<SimpleBezierPath>::start(start)
        .line_to(Coord2(4.0 * v.0, 4.0 * v.1))
        .line_to(Coord2(4.0 * n.0, 4.0 * n.1))
        .line_to(start)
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
    assert_eq!(order.len(), 6);
    assert_eq!(order.iter().copied().collect::<std::collections::HashSet<_>>().len(), 6);
    assert!(order.iter().all(|index| *index < 6));

    let labels = [11, 22, 33, 44, 55, 66];
    let paths = order.iter().copied().map(triangle).collect::<Vec<_>>();
    let mut graph = GraphPath::from_path(&paths[0], labels[order[0]]);
    for position in 1..order.len() {
        graph = graph.collide(GraphPath::from_path(&paths[position], labels[order[position]]), 0.01);
    }
    emit(&graph);
}
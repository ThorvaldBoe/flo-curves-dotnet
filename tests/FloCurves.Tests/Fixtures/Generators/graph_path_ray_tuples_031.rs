use flo_curves::bezier::path::*;
use flo_curves::Coord2;

fn emit(name: &str, graph: &GraphPath<Coord2, i32>, ray: (Coord2, Coord2)) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    let hits = graph.ray_collisions(&ray);
    println!("case,{name},{}", hits.len());
    for (index, (collision, curve_t, line_t, position)) in hits.iter().enumerate() {
        let (kind, edge) = match collision {
            GraphRayCollision::SingleEdge(edge) => (0, edge),
            GraphRayCollision::Intersection(edge) => (1, edge),
        };
        let edge_ordinal = edge_refs.iter().position(|candidate| candidate == edge).unwrap();
        println!(
            "hit,{name},{index},{kind},{edge_ordinal},{curve_t:.17},{line_t:.17},{:.17},{:.17}",
            position.0, position.1,
        );
    }
}

fn path(points: &[Coord2]) -> SimpleBezierPath {
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(points[0]);
    for point in &points[1..] {
        builder = builder.line_to(*point);
    }
    builder.build()
}

fn main() {
    let square = path(&[
        Coord2(0.0, 0.0), Coord2(10.0, 0.0), Coord2(10.0, 10.0),
        Coord2(0.0, 10.0), Coord2(0.0, 0.0),
    ]);
    let square_graph = GraphPath::from_path(&square, 0);
    emit("square_crossings", &square_graph, (Coord2(-2.0, 5.0), Coord2(-1.0, 5.0)));
    emit("square_vertex_diagonal", &square_graph, (Coord2(-1.0, -1.0), Coord2(0.0, 0.0)));

    let arch = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .curve_to((Coord2(0.0, 8.0), Coord2(10.0, 8.0)), Coord2(10.0, 0.0))
        .line_to(Coord2(0.0, 0.0))
        .build();
    let arch_graph = GraphPath::from_path(&arch, 0);
    emit("cubic_two_crossings", &arch_graph, (Coord2(-1.0, 3.0), Coord2(1.0, 3.0)));
    emit("cubic_tangent", &arch_graph, (Coord2(-1.0, 6.0), Coord2(1.0, 6.0)));

    let left = path(&[
        Coord2(1.0, 1.0), Coord2(1.0, 3.0), Coord2(3.0, 2.0), Coord2(1.0, 1.0),
    ]);
    let right = path(&[
        Coord2(6.0, 1.0), Coord2(6.0, 3.0), Coord2(3.0, 2.0), Coord2(6.0, 1.0),
    ]);
    let branch = GraphPath::from_path(&left, 0)
        .collide(GraphPath::from_path(&right, 0), 0.01);
    emit("figure_eight_branch", &branch, (Coord2(8.0, 2.0), Coord2(7.0, 2.0)));

    let interior_point = path(&[
        Coord2(1.0, 1.0), Coord2(5.0, 1.0), Coord2(5.0, 5.0),
        Coord2(2.0, 2.0), Coord2(4.0, 2.0), Coord2(1.0, 5.0), Coord2(1.0, 1.0),
    ]);
    let mut interior_point_graph = GraphPath::from_path(&interior_point, 0);
    interior_point_graph.self_collide(0.01);
    emit("interior_point_branch", &interior_point_graph,
        (Coord2(0.0, 3.0), Coord2(1.0, 3.0)));

    let rectangle = path(&[
        Coord2(1.0, 1.0), Coord2(5.0, 1.0), Coord2(5.0, 5.0),
        Coord2(1.0, 5.0), Coord2(1.0, 1.0),
    ]);
    let rectangle_graph = GraphPath::from_path(&rectangle, 0);
    emit("convex_collinear_boundary", &rectangle_graph,
        (Coord2(5.0, 0.0), Coord2(5.0, 5.0)));

    let concave = path(&[
        Coord2(1.0, 1.0), Coord2(5.0, 1.0), Coord2(5.0, 5.0),
        Coord2(6.0, 7.0), Coord2(3.0, 7.0), Coord2(1.0, 5.0), Coord2(1.0, 1.0),
    ]);
    let concave_graph = GraphPath::from_path(&concave, 0);
    emit("concave_collinear_run", &concave_graph,
        (Coord2(5.0, 0.0), Coord2(5.0, 5.0)));
}

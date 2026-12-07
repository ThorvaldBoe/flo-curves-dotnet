use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;

fn main() {
    let ring1 = Circle::new(Coord2(2.0, 2.0), 2.0).to_path::<SimpleBezierPath>();
    let ring2 = Circle::new(Coord2(2.0, 2.0), 1.7).to_path::<SimpleBezierPath>();
    let crossbar = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.2, 0.9))
        .line_to(Coord2(0.2, 1.1))
        .line_to(Coord2(3.8, 1.1))
        .line_to(Coord2(3.8, 0.9))
        .line_to(Coord2(0.2, 0.9))
        .build();

    let paths = vec![ring1, ring2, crossbar];
    let mut graph = GraphPath::new();
    graph = graph.merge(GraphPath::from_merged_paths(
        paths.iter().map(|path| (path, PathLabel(0, PathDirection::from(path)))),
    ));
    graph.self_collide(0.01);
    graph.round(0.01);

    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    let hits = graph.ray_collisions(&(
        Coord2(0.3853378796624052, 0.7560017173290998),
        Coord2(0.385337879662404, 1.0999999999999999),
    ));

    println!("hits,{}", hits.len());
    for (index, (collision, curve_t, line_t, position)) in hits.iter().enumerate() {
        let (kind, edge) = match collision {
            GraphRayCollision::SingleEdge(edge) => (0, edge),
            GraphRayCollision::Intersection(edge) => (1, edge),
        };
        let edge_index = edge_refs.iter().position(|candidate| candidate == edge).unwrap();
        println!(
            "hit,{index},{kind},{edge_index},{curve_t:.17},{line_t:.17},{:.17},{:.17}",
            position.0, position.1,
        );
    }
}

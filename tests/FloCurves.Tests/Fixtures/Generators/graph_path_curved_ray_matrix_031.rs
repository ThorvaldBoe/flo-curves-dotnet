use flo_curves::bezier::path::*;
use flo_curves::arc::Circle;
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
        println!("hit,{name},{index},{kind},{edge_ordinal},{curve_t:.17},{line_t:.17},{:.17},{:.17}", position.0, position.1);
    }
}

fn main() {
    let outer1 = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();     let first: GraphPath<Coord2, i32> = GraphPath::from_path(&outer1, 1);
    let outer2 = Circle::new(Coord2(12.9, 5.0), 4.0).to_path::<SimpleBezierPath>();     let second: GraphPath<Coord2, i32> = GraphPath::from_path(&outer2, 2);
    let graph = first.collide(second, 0.01);
    for point in 0..graph.num_points() {
        if graph.edges_for_point(point).count() < 2 { continue; }
        let p = graph.point_position(point);
        for (name, dx, dy) in [("h", 1.0, 0.0), ("v", 0.0, 1.0), ("d1", 1.0, 1.0), ("d2", 1.0, -1.0)] {
            for (side, sign) in [("neg", -1.0), ("pos", 1.0)] {
                let start = Coord2(p.0 + sign * dx * 2.0, p.1 + sign * dy * 2.0);
                let end = Coord2(p.0 + sign * dx, p.1 + sign * dy);
                emit(&format!("node{point}_{name}_{side}"), &graph, (start, end));
            }
        }
    }
}

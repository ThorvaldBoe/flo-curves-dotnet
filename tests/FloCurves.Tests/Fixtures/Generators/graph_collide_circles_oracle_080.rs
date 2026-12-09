use flo_curves::*;
use flo_curves::arc::Circle;
use flo_curves::bezier::path::*;

fn main() {
    let circle1 = Circle::new(Coord2(5.0, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let circle2 = Circle::new(Coord2(12.9, 5.0), 4.0).to_path::<SimpleBezierPath>();
    let graph = GraphPath::from_path(&circle1, 1)
        .collide(GraphPath::from_path(&circle2, 2), 0.01);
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

    // Use the public edge-reference ordering to serialize exact successor
    // links without relying on GraphEdgeRef's crate-private fields.
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
        let following_ref = graph.following_edge_ref(*edge_ref);
        let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref);
        match following_index {
            Some(index) => println!("following,{edge_index},{index}"),
            None => println!("following,{edge_index},none"),
        }
    }
}

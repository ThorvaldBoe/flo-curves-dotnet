use flo_curves::*;
use flo_curves::arc::Circle;
use flo_curves::bezier::path::*;

fn main() {
    let cases = [
        (0, 1.0, 0.0, 0.0, 0.01),
        (1, 10.0, 0.0, 0.0, 0.1),
        (2, 0.001, 0.0, 0.0, 0.00001),
        (3, 1.0, 100_000_000.0, -100_000_000.0, 0.01),
    ];

    for (case_id, scale, offset_x, offset_y, accuracy) in cases {
        let first = Circle::new(Coord2(offset_x, offset_y), 10.0 * scale)
            .to_path::<SimpleBezierPath>();
        let second = Circle::new(
            Coord2(offset_x + 12.0 * scale, offset_y),
            10.0 * scale,
        ).to_path::<SimpleBezierPath>();
        let graph = GraphPath::from_path(&first, 1)
            .collide(GraphPath::from_path(&second, 2), accuracy);

        println!("case,{case_id},{scale:.17},{offset_x:.17},{offset_y:.17},{accuracy:.17}");
        println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
        for point_index in 0..graph.num_points() {
            let point = graph.point_position(point_index);
            println!("point,{case_id},{point_index},{:.17},{:.17}", point.0, point.1);
            for edge in graph.edges_for_point(point_index) {
                let (control1, control2) = edge.control_points();
                println!("edge,{case_id},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                    edge.start_point_index(), edge.end_point_index(), edge.label(),
                    control1.0, control1.1, control2.0, control2.1, edge.kind());
            }
        }

        let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
        for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
            let following_ref = graph.following_edge_ref(*edge_ref);
            let following_index = edge_refs.iter().position(|candidate| *candidate == following_ref);
            match following_index {
                Some(index) => println!("following,{case_id},{edge_index},{index}"),
                None => println!("following,{case_id},{edge_index},none"),
            }
        }
    }
}

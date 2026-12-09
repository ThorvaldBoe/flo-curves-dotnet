use flo_curves::*;
use flo_curves::bezier::path::*;
use rand::prelude::*;

const CASES: usize = 48;

fn main() {
    let mut rng = StdRng::from_seed([
        96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111,
        112, 113, 114, 115, 116, 117, 118, 119, 120, 121, 122, 123, 124, 125, 126, 127,
    ]);

    for case_id in 0..CASES {
        let x = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let y = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let width = rng.gen_range(40_i32..121) as f64 / 4.0;
        let height = rng.gen_range(20_i32..81) as f64 / 4.0;
        let depth = rng.gen_range(12_i32..41) as f64 / 4.0;
        let target_width_random = rng.gen_range(32_i32..101) as f64 / 4.0;
        let target_height_random = rng.gen_range(16_i32..61) as f64 / 4.0;
        let target_depth_random = rng.gen_range(8_i32..33) as f64 / 4.0;
        let (target_x, target_y, target_width, target_height, target_depth) = match case_id % 6 {
            0 => (x + width + rng.gen_range(4_i32..21) as f64 / 4.0, y,
                target_width_random, target_height_random, target_depth_random),
            1 => (x + width * 0.45, y - height * 0.15,
                target_width_random, target_height_random, target_depth_random),
            2 => (x + width * 0.15, y + height * 0.35,
                width * 0.65, height * 0.75, depth * 0.75),
            3 => (x + width * 0.25, y - depth + 0.5 + depth * 0.25,
                width * 0.5, height * 0.25, depth * 0.25),
            4 => (x, y, width, height, depth),
            _ => (x + width * 0.25, y + height * 0.6,
                width * 0.75, height * 0.8, depth),
        };
        let reverse_first = case_id % 2 == 1;
        let reverse_second = case_id % 3 == 0;
        let first = cubic_loop(x, y, width, height, depth);
        let second = cubic_loop(target_x, target_y, target_width, target_height, target_depth);
        let first = if reverse_first { first.reversed::<SimpleBezierPath>() } else { first };
        let second = if reverse_second { second.reversed::<SimpleBezierPath>() } else { second };
        let graph = GraphPath::from_path(&first, 1)
            .collide(GraphPath::from_path(&second, 2), 0.01);

        println!("case,{case_id},{x:.17},{y:.17},{width:.17},{height:.17},{depth:.17},{target_x:.17},{target_y:.17},{target_width:.17},{target_height:.17},{target_depth:.17},{},{}",
            reverse_first as u8, reverse_second as u8);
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

        // Canonical edge indices follow all_edge_refs() order. Resolve
        // successors by equality without depending on GraphEdgeRef internals.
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

fn cubic_loop(x: f64, y: f64, width: f64, height: f64, depth: f64) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(x, y))
        .curve_to((Coord2(x + width / 3.0, y + height), Coord2(x + 2.0 * width / 3.0, y + height)),
            Coord2(x + width, y))
        .line_to(Coord2(x + width, y - depth))
        .line_to(Coord2(x, y - depth))
        .line_to(Coord2(x, y))
        .build()
}

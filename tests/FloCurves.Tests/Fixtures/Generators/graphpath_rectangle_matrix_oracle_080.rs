use flo_curves::*;
use flo_curves::bezier::path::*;
use rand::prelude::*;

const CASES: usize = 48;

fn main() {
    let mut rng = StdRng::from_seed([
        32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
        48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63,
    ]);

    for case_id in 0..CASES {
        let ax = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let ay = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let aw = rng.gen_range(20_i32..65) as f64 / 4.0;
        let ah = rng.gen_range(20_i32..65) as f64 / 4.0;
        let bw = rng.gen_range(20_i32..65) as f64 / 4.0;
        let bh = rng.gen_range(20_i32..65) as f64 / 4.0;
        let (bx, by, bw, bh) = match case_id % 6 {
            0 => (ax + aw + rng.gen_range(1_i32..9) as f64 / 4.0, ay, bw, bh),
            1 => {
                let inset_x = rng.gen_range(1_i32..5) as f64 / 4.0;
                let inset_y = rng.gen_range(1_i32..5) as f64 / 4.0;
                (ax + inset_x, ay + inset_y, aw - 2.0 * inset_x, ah - 2.0 * inset_y)
            }
            2 => (ax + aw / 2.0, ay - bh / 3.0, bw, bh),
            3 => (ax + aw - 0.5, ay + ah - 0.5, bw, bh),
            4 => (ax + aw, ay + ah - bh / 2.0, bw, bh),
            _ => (ax, ay, aw, ah),
        };
        let reverse_first = case_id % 2 == 1;
        let reverse_second = case_id % 3 == 0;
        let first_path = rectangle(ax, ay, aw, ah, reverse_first);
        let second_path = rectangle(bx, by, bw, bh, reverse_second);
        let graph = GraphPath::from_path(&first_path, 1)
            .collide(GraphPath::from_path(&second_path, 2), 0.1);

        println!("case,{case_id},{ax:.17},{ay:.17},{aw:.17},{ah:.17},{bx:.17},{by:.17},{bw:.17},{bh:.17},{},{}",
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

        // Canonical indices follow all_edge_refs() order; resolve each
        // following reference by equality without reading private fields.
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

fn rectangle(x: f64, y: f64, width: f64, height: f64, reverse: bool) -> SimpleBezierPath {
    let mut points = vec![
        Coord2(x, y),
        Coord2(x + width, y),
        Coord2(x + width, y + height),
        Coord2(x, y + height),
        Coord2(x, y),
    ];
    if reverse {
        points.reverse();
    }
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(points[0]);
    for point in points.iter().skip(1) {
        builder = builder.line_to(*point);
    }
    builder.build()
}

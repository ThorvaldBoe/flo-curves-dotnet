use flo_curves::*;
use flo_curves::bezier::path::*;
use rand::prelude::*;

const CASES_PER_SEED: usize = 48;
const SEEDS: [[u8; 32]; 5] = [
    [
        160, 161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 171, 172, 173, 174, 175,
        176, 177, 178, 179, 180, 181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191,
    ],
    [
        192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207,
        208, 209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222, 223,
    ],
    [
        224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239,
        240, 241, 242, 243, 244, 245, 246, 247, 248, 249, 250, 251, 252, 253, 254, 255,
    ],
    [
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
        16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
    ],
    [
        32, 33, 34, 35, 36, 37, 38, 39, 40, 41, 42, 43, 44, 45, 46, 47,
        48, 49, 50, 51, 52, 53, 54, 55, 56, 57, 58, 59, 60, 61, 62, 63,
    ],
];
const DIRECTIONS: [(f64, f64); 6] = [
    (1.0, 0.0),
    (0.5, 0.8660254037844386),
    (-0.5, 0.8660254037844386),
    (-1.0, 0.0),
    (-0.5, -0.8660254037844386),
    (0.5, -0.8660254037844386),
];

#[derive(Clone, Copy)]
struct Point(f64, f64);

struct LoopSpec {
    start: Point,
    segments: Vec<(Point, Point, Point)>,
}

impl LoopSpec {
    fn path(&self) -> SimpleBezierPath {
        let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(self.start.0, self.start.1));
        for (control1, control2, end) in &self.segments {
            builder = builder.curve_to(
                (Coord2(control1.0, control1.1), Coord2(control2.0, control2.1)),
                Coord2(end.0, end.1),
            );
        }
        builder.build()
    }

    fn write_input(&self) {
        print!(",{:.17},{:.17}", self.start.0, self.start.1);
        for (control1, control2, end) in &self.segments {
            print!(",{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                control1.0, control1.1, control2.0, control2.1, end.0, end.1);
        }
    }
}

fn irregular_loop(cx: f64, cy: f64, rx: f64, ry: f64, rng: &mut StdRng) -> LoopSpec {
    let mut anchors = Vec::with_capacity(7);
    for (index, (dx, dy)) in DIRECTIONS.iter().copied().enumerate() {
        let radial = if index % 2 == 0 {
            rng.gen_range(88_i32..113) as f64 / 100.0
        } else {
            rng.gen_range(60_i32..77) as f64 / 100.0
        };
        let tangent = rng.gen_range(-9_i32..10) as f64 / 100.0;
        anchors.push(Point(
            cx + rx * (dx * radial - dy * tangent),
            cy + ry * (dy * radial + dx * tangent),
        ));
    }
    anchors.push(anchors[0]);

    let mut segments = Vec::with_capacity(6);
    let scale = rx.min(ry);
    for index in 0..6 {
        let start = anchors[index];
        let end = anchors[index + 1];
        let dx = end.0 - start.0;
        let dy = end.1 - start.1;
        let chord = (dx * dx + dy * dy).sqrt();
        let ux = dx / chord;
        let uy = dy / chord;
        let nx = -uy;
        let ny = ux;
        let first_handle = rng.gen_range(24_i32..39) as f64 / 100.0;
        let second_handle = rng.gen_range(24_i32..39) as f64 / 100.0;
        let first_offset = rng.gen_range(-7_i32..8) as f64 / 100.0 * scale;
        let second_offset = rng.gen_range(-7_i32..8) as f64 / 100.0 * scale;
        let control1 = Point(
            start.0 + ux * chord * first_handle + nx * first_offset,
            start.1 + uy * chord * first_handle + ny * first_offset,
        );
        let control2 = Point(
            end.0 - ux * chord * second_handle + nx * second_offset,
            end.1 - uy * chord * second_handle + ny * second_offset,
        );
        segments.push((control1, control2, end));
    }

    LoopSpec { start: anchors[0], segments }
}

fn main() {
    for (seed_index, seed) in SEEDS.iter().enumerate() {
      let mut rng = StdRng::from_seed(*seed);
      for case_in_seed in 0..CASES_PER_SEED {
        let case_id = seed_index * CASES_PER_SEED + case_in_seed;
        let center_x = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let center_y = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let rx1 = rng.gen_range(40_i32..81) as f64 / 4.0;
        let ry1 = rng.gen_range(36_i32..77) as f64 / 4.0;
        let mut rx2 = rng.gen_range(32_i32..73) as f64 / 4.0;
        let mut ry2 = rng.gen_range(28_i32..69) as f64 / 4.0;
        let category = case_id % 6;
        let (dx, dy) = match category {
            0 => (rx1 + rx2 + 4.0, 0.05 * (ry1 + ry2)),
            1 => {
                rx2 = rx1 * 0.36;
                ry2 = ry1 * 0.36;
                (0.04 * rx1, -0.03 * ry1)
            }
            2 => (0.43 * (rx1 + rx2), 0.06 * (ry1 + ry2)),
            3 => (-0.06 * (rx1 + rx2), 0.43 * (ry1 + ry2)),
            4 => (0.31 * (rx1 + rx2), 0.29 * (ry1 + ry2)),
            _ => (-0.38 * (rx1 + rx2), -0.17 * (ry1 + ry2)),
        };
        let reverse_first = case_id % 2 == 1;
        let reverse_second = case_id % 3 == 0;
        let first = irregular_loop(center_x, center_y, rx1, ry1, &mut rng);
        let second = irregular_loop(center_x + dx, center_y + dy, rx2, ry2, &mut rng);
        let first_path = if reverse_first { first.path().reversed::<SimpleBezierPath>() } else { first.path() };
        let second_path = if reverse_second { second.path().reversed::<SimpleBezierPath>() } else { second.path() };
        let graph = GraphPath::from_path(&first_path, 1)
            .collide(GraphPath::from_path(&second_path, 2), 0.01);

        print!("case,{case_id},{},{}", reverse_first as u8, reverse_second as u8);
        first.write_input();
        second.write_input();
        println!();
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
}

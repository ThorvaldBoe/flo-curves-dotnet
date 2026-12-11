use flo_curves::*;
use flo_curves::bezier::path::*;
use rand::prelude::*;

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
    fn path(&self, scale: f64, offset_x: f64, offset_y: f64) -> SimpleBezierPath {
        let transform = |point: Point| {
            Coord2(point.0 * scale + offset_x, point.1 * scale + offset_y)
        };
        let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(transform(self.start));
        for (control1, control2, end) in &self.segments {
            builder = builder.curve_to(
                (transform(*control1), transform(*control2)),
                transform(*end),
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
    // Three fixed irregular partial-overlap pairs, each generated from an
    // independent seed. The 76 raw path components are serialized in every
    // case header, and transforms apply only to the collision inputs.
    let seeds = [
        ([
            208, 209, 210, 211, 212, 213, 214, 215, 216, 217, 218, 219, 220, 221, 222, 223,
            224, 225, 226, 227, 228, 229, 230, 231, 232, 233, 234, 235, 236, 237, 238, 239,
        ], 0),
        ([
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
            16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
        ], 8),
        ([
            80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95,
            96, 97, 98, 99, 100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111,
        ], 16),
    ];
    let cases = [
        (0, 1.0, 0.0, 0.0, 0.01),
        (1, 10.0, 0.0, 0.0, 0.1),
        (2, 0.001, 0.0, 0.0, 0.00001),
        (3, 1.0, 100_000_000.0, -100_000_000.0, 0.01),
        (4, 0.000001, 0.0, 0.0, 0.00000001),
        (5, 1_000_000.0, 0.0, 0.0, 10_000.0),
        (6, 1.0, 1_000_000_000_000.0, -1_000_000_000_000.0, 0.01),
        (7, 1_000.0, -1_000_000_000.0, 1_000_000_000.0, 10.0),
    ];

    for (seed, case_offset) in seeds {
        let mut rng = StdRng::from_seed(seed);
        let first = irregular_loop(0.0, 0.0, 30.0, 25.0, &mut rng);
        let second = irregular_loop(18.0, 3.0, 25.0, 21.0, &mut rng);

        for (case_id, scale, offset_x, offset_y, accuracy) in cases {
            let case_id = case_offset + case_id;
            let first_path = first.path(scale, offset_x, offset_y);
            let second_path = second.path(scale, offset_x, offset_y);
            let graph = GraphPath::from_path(&first_path, 1)
                .collide(GraphPath::from_path(&second_path, 2), accuracy);

            print!("case,{case_id},{scale:.17},{offset_x:.17},{offset_y:.17},{accuracy:.17},0,0");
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

use flo_curves::*;
use flo_curves::arc::Circle;
use flo_curves::bezier::path::*;
use rand::prelude::*;

const CASES: usize = 48;

fn main() {
    let mut rng = StdRng::from_seed([
        64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79,
        80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90, 91, 92, 93, 94, 95,
    ]);

    for case_id in 0..CASES {
        let center_x = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let center_y = rng.gen_range(-160_i32..160) as f64 / 4.0;
        let unit = rng.gen_range(2_i32..11) as f64 / 4.0;
        let category = case_id % 6;
        let (radius1, radius2, dx, dy) = match category {
            0 => (3.0 * unit, 2.0 * unit, 6.0 * unit, 0.0),
            1 => (8.0 * unit, 2.0 * unit, 3.0 * unit, 0.0),
            2 => {
                let (dx, dy) = match (case_id / 6) % 4 {
                    0 => (3.0 * unit, 4.0 * unit),
                    1 => (-4.0 * unit, 3.0 * unit),
                    2 => (-3.0 * unit, -4.0 * unit),
                    _ => (4.0 * unit, -3.0 * unit),
                };
                (4.0 * unit, 4.0 * unit, dx, dy)
            }
            3 => (4.0 * unit, 4.0 * unit, 7.5 * unit, 0.0),
            4 => (4.0 * unit, 4.0 * unit, 0.0, 0.0),
            _ => (8.0 * unit, 4.0 * unit, 0.0, 0.0),
        };
        let center2_x = center_x + dx;
        let center2_y = center_y + dy;
        let reverse_first = case_id % 2 == 1;
        let reverse_second = case_id % 3 == 0;
        let circle1 = Circle::new(Coord2(center_x, center_y), radius1).to_path::<SimpleBezierPath>();
        let circle2 = Circle::new(Coord2(center2_x, center2_y), radius2).to_path::<SimpleBezierPath>();
        let circle1 = if reverse_first { circle1.reversed::<SimpleBezierPath>() } else { circle1 };
        let circle2 = if reverse_second { circle2.reversed::<SimpleBezierPath>() } else { circle2 };
        let graph = GraphPath::from_path(&circle1, 1)
            .collide(GraphPath::from_path(&circle2, 2), 0.01);

        println!("case,{case_id},{center_x:.17},{center_y:.17},{radius1:.17},{center2_x:.17},{center2_y:.17},{radius2:.17},{},{}",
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
    }
}
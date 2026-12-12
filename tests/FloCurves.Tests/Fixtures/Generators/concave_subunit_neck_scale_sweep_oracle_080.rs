use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

fn polygon_ray_cast(vertices: &[Coord2], from: Coord2, to: Coord2) -> Vec<RayCollision<Coord2, usize>> {
    let ray = to - from;
    let mut collisions = Vec::new();
    for index in 0..vertices.len() {
        let start = vertices[index];
        let edge = vertices[(index + 1) % vertices.len()] - start;
        let delta = start - from;
        let determinant = ray.0 * edge.1 - ray.1 * edge.0;
        if determinant.abs() < 1.0e-12 { continue; }
        let ray_position = (delta.0 * edge.1 - delta.1 * edge.0) / determinant;
        let edge_position = (delta.0 * ray.1 - delta.1 * ray.0) / determinant;
        if edge_position < -1.0e-12 || edge_position > 1.0 + 1.0e-12 { continue; }
        collisions.push((ray_position, RayCollision::new(from + ray * ray_position, index)));
    }
    collisions.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
    collisions.into_iter().map(|(_, hit)| hit).collect()
}

fn vertices(width: f64) -> Vec<Coord2> {
    let left = 50.0 - width / 2.0;
    let right = 50.0 + width / 2.0;
    vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 19.0),
        Coord2(right, 19.0), Coord2(right, 38.0), Coord2(100.0, 38.0),
        Coord2(100.0, 60.0), Coord2(0.0, 60.0), Coord2(0.0, 40.0),
        Coord2(left, 40.0), Coord2(left, 22.0), Coord2(0.0, 22.0),
    ]
}

fn main() {
    let widths = [
        ("w5e-3", 0.005), ("w5e-5", 0.00005), ("w5e-7", 0.0000005),
        ("w5e-9", 0.000000005), ("w5e-11", 0.00000000005),
        ("w5e-12", 0.000000000005), ("w5e-13", 0.0000000000005),
        ("w5e-14", 0.00000000000005), ("w5e-15", 0.000000000000005),
    ];
    for (width_name, width) in widths {
        let left = 50.0 - width / 2.0;
        let right = 50.0 + width / 2.0;
        let delta = width * 0.2;
        let seeds = [
            ("center", 50.0, 30.0),
            ("near_left", 50.0 - delta, 30.0),
            ("near_right", 50.0 + delta, 30.0),
            ("edge_left", left, 30.0),
            ("edge_right", right, 30.0),
            ("reflex_left", left, 22.0),
            ("reflex_right", right, 38.0),
        ];
        for (seed_name, x, y) in seeds {
            let name = format!("{width_name}_{seed_name}");
            let polygon = vertices(width);
            let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
                Coord2(x, y), &FillSettings::default(),
                |from, to| polygon_ray_cast(&polygon, from, to))
                .expect("concave fill returned None");
            println!("case,{name},{x:.17},{y:.17},{}", paths.len());
            for (path_index, path) in paths.iter().enumerate() {
                let curves = path.to_curves::<Curve<Coord2>>();
                println!("path,{name},{path_index},{}", curves.len());
                for (curve_index, curve) in curves.iter().enumerate() {
                    let start = curve.start_point();
                    let (control1, control2) = curve.control_points();
                    let end = curve.end_point();
                    println!("curve,{name},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                        start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
                }
            }
            let contour = PathContour::from_path(paths, ContourSize(101, 101));
            for &(qx, qy) in &[(50, 30), (49, 30), (51, 30), (25, 30), (75, 30), (50, 10), (50, 50), (100, 30)] {
                let inside = contour_point_is_inside(&contour, ContourPosition(qx, qy));
                println!("topology,{name},{qx},{qy},{inside}");
            }
        }
    }
}

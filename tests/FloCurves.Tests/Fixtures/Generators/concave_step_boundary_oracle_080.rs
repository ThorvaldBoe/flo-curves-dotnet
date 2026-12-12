use flo_curves::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;
use flo_curves::bezier::Curve;

fn polygon_ray_cast(vertices: Vec<Coord2>) -> impl Fn(Coord2, Coord2) -> Vec<RayCollision<Coord2, usize>> {
    move |from: Coord2, to: Coord2| {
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
}

fn main() {
    let cases = [
        ("below", f64::from_bits(10.0f64.to_bits() - 1)),
        ("equal", 10.0),
        ("above", f64::from_bits(10.0f64.to_bits() + 1)),
    ];
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 40.0),
        Coord2(40.0, 40.0), Coord2(40.0, 100.0), Coord2(0.0, 100.0),
    ];

    for (name, step) in cases {
        let settings = FillSettings::default().with_step(step);
        let paths = flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
            Coord2(20.0, 20.0), &settings, polygon_ray_cast(vertices.clone())).expect("No fill paths");
        let curve_count: usize = paths.iter().map(|path| path.to_curves::<Curve<Coord2>>().len()).sum();
        println!("case,{name},{step:.17},{},{}", paths.len(), curve_count);
        for (path_index, path) in paths.iter().enumerate() {
            for (curve_index, curve) in path.to_curves::<Curve<Coord2>>().iter().enumerate() {
                let start = curve.start_point();
                let controls = curve.control_points();
                let end = curve.end_point();
                println!("curve,{name},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                    start.0, start.1, controls.0.0, controls.0.1, controls.1.0, controls.1.1, end.0, end.1);
            }
        }

        let contour = PathContour::from_path(paths, ContourSize(101, 101));
        for &(x, y) in &[(20, 20), (80, 20), (20, 80), (80, 80)] {
            println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
        }
    }
}

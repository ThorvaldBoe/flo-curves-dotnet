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

fn main() {
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(200.0, 0.0), Coord2(200.0, 38.0),
        Coord2(104.0, 38.0), Coord2(104.0, 76.0), Coord2(200.0, 76.0),
        Coord2(200.0, 120.0), Coord2(0.0, 120.0), Coord2(0.0, 80.0),
        Coord2(96.0, 80.0), Coord2(96.0, 44.0), Coord2(0.0, 44.0),
    ];
    let cast_vertices = vertices.clone();
    let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
        Coord2(100.0, 20.0), &FillSettings::default(),
        move |from, to| polygon_ray_cast(&cast_vertices, from, to))
        .expect("concave fill returned None");
    println!("case,0,{}", paths.len());
    for (path_index, path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{path_index},{}", curves.len());
        for (curve_index, curve) in curves.iter().enumerate() {
            println!("curve,{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                curve.start_point().0, curve.start_point().1,
                curve.control_points().0.0, curve.control_points().0.1,
                curve.control_points().1.0, curve.control_points().1.1,
                curve.end_point().0, curve.end_point().1);
        }
    }

    let contour = PathContour::from_path(paths, ContourSize(201, 121));
    for &(x, y) in &[(100, 20), (100, 60), (90, 60), (110, 60), (50, 60), (150, 100)] {
        let inside = contour_point_is_inside(&contour, ContourPosition(x, y));
        println!("topology,{x},{y},{inside}");
    }
}

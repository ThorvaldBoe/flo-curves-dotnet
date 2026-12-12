use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;
use flo_curves::bezier::Curve;
use flo_curves::geo::Coord2;
use flo_curves::BezierCurve;
use std::env;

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
    let cases = [
        ("left_lobe", Coord2(20.0, 50.0)),
        ("right_lobe", Coord2(80.0, 40.0)),
        ("neck_center", Coord2(50.0, 45.0)),
        ("neck_upper_inside", Coord2(50.0, 40.001)),
        ("neck_lower_inside", Coord2(50.0, 49.999)),
        ("neck_upper_edge", Coord2(50.0, 40.0)),
        ("neck_lower_edge", Coord2(50.0, 50.0)),
        ("reflex_left_upper", Coord2(35.0, 40.0)),
        ("reflex_right_upper", Coord2(65.0, 40.0)),
        ("reflex_right_lower", Coord2(65.0, 50.0)),
        ("reflex_left_lower", Coord2(35.0, 50.0)),
        ("near_left_upper_inside", Coord2(35.001, 40.001)),
        ("near_left_upper_outside", Coord2(35.001, 39.999)),
        ("near_right_upper_inside", Coord2(64.999, 40.001)),
        ("near_right_upper_outside", Coord2(64.999, 39.999)),
        ("near_right_lower_inside", Coord2(64.999, 49.999)),
        ("near_right_lower_outside", Coord2(64.999, 50.001)),
        ("upper_notch", Coord2(50.0, 30.0)),
        ("lower_notch", Coord2(50.0, 60.0)),
        ("outside_left", Coord2(-1.0, 50.0)),
    ];
    let index: usize = env::args().nth(1).expect("seed index required").parse().unwrap();
    let (name, seed) = cases[index];
    let vertices = [
        Coord2(5.0, 20.0), Coord2(35.0, 20.0), Coord2(35.0, 40.0),
        Coord2(65.0, 40.0), Coord2(65.0, 10.0), Coord2(95.0, 10.0),
        Coord2(95.0, 70.0), Coord2(65.0, 70.0), Coord2(65.0, 50.0),
        Coord2(35.0, 50.0), Coord2(35.0, 80.0), Coord2(5.0, 80.0),
    ];
    let paths = flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
        seed, &FillSettings::default(), |from, to| polygon_ray_cast(&vertices, from, to))
        .expect("concave fill returned None");
    println!("case,{name},{:.17},{:.17},{}", seed.0, seed.1, paths.len());
    for (path_index, path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{name},{path_index},{}", curves.len());
        for (curve_index, curve) in curves.iter().enumerate() {
            let (control_1, control_2) = curve.control_points();
            let start = curve.start_point();
            let end = curve.end_point();
            println!("curve,{name},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control_1.0, control_1.1, control_2.0, control_2.1, end.0, end.1);
        }
    }
    let contour = PathContour::from_path(paths, ContourSize(101, 101));
    let topology_samples = [
        (20,50), (50,45), (80,40), (50,30), (50,60),
        (35,40), (65,40), (65,50), (35,50), (35,30),
        (65,30), (35,60), (65,60), (5,50), (95,40),
        (0,0), (100,90),
    ];
    for (x, y) in topology_samples {
        println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
    }
}

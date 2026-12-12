use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;
use flo_curves::bezier::Curve;
use flo_curves::geo::Coord2;
use flo_curves::BezierCurve;

fn polygon_ray_cast(vertices: Vec<Coord2>) -> impl Fn(Coord2, Coord2) -> Vec<RayCollision<Coord2, usize>> {
    move |from, to| {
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
        ("body_center", Coord2(50.0, 25.0)),
        ("left_body", Coord2(10.0, 20.0)),
        ("right_body", Coord2(90.0, 20.0)),
        ("right_upper_body", Coord2(90.0, 60.0)),
        ("middle_lobe", Coord2(52.0, 75.0)),
        ("left_lobe", Coord2(30.0, 35.0)),
        ("reflex_1", Coord2(70.0, 80.0)),
        ("reflex_2", Coord2(47.0, 66.0)),
        ("reflex_3", Coord2(22.0, 55.0)),
        ("near_1_inside", Coord2(70.0, 79.0)),
        ("near_1_outside", Coord2(70.0, 81.0)),
        ("near_2_inside", Coord2(47.0, 65.0)),
        ("near_2_outside", Coord2(47.0, 67.0)),
        ("near_3_inside", Coord2(22.0, 54.0)),
        ("near_3_outside", Coord2(22.0, 56.0)),
        ("outside_above", Coord2(50.0, 105.0)),
        ("outside_left", Coord2(-1.0, 50.0)),
        ("outside_right", Coord2(101.0, 50.0)),
        ("outer_vertex", Coord2(0.0, 0.0)),
    ];
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 100.0), Coord2(82.0, 100.0),
        Coord2(70.0, 80.0), Coord2(62.0, 97.0), Coord2(47.0, 66.0), Coord2(40.0, 90.0),
        Coord2(22.0, 55.0), Coord2(10.0, 80.0), Coord2(0.0, 70.0),
    ];
    let topology_samples = [
        (10, 20), (50, 25), (90, 20), (90, 60), (52, 75), (30, 35),
        (70, 80), (47, 66), (22, 55), (70, 79), (70, 81), (47, 65),
        (47, 67), (22, 54), (22, 56),
    ];
    for (name, seed) in cases {
        let paths = flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
            seed, &FillSettings::default(), polygon_ray_cast(vertices.clone()))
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
        for &(x, y) in &topology_samples {
            println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
        }
    }
}

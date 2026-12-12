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
        ("center", Coord2(55.0, 50.0)),
        ("north_arm", Coord2(55.0, 20.0)),
        ("south_arm", Coord2(55.0, 80.0)),
        ("west_arm", Coord2(20.0, 50.0)),
        ("east_arm", Coord2(85.0, 50.0)),
        ("reflex_nw", Coord2(45.0, 40.0)),
        ("reflex_ne", Coord2(65.0, 40.0)),
        ("reflex_se", Coord2(65.0, 60.0)),
        ("reflex_sw", Coord2(45.0, 60.0)),
        ("near_nw_inside", Coord2(45.001, 40.001)),
        ("near_nw_outside", Coord2(44.999, 39.999)),
        ("near_ne_inside", Coord2(64.999, 40.001)),
        ("near_ne_outside", Coord2(65.001, 39.999)),
        ("north_boundary", Coord2(55.0, 0.0)),
        ("west_boundary", Coord2(0.0, 50.0)),
        ("northwest_exterior", Coord2(20.0, 20.0)),
        ("southeast_exterior", Coord2(80.0, 80.0)),
    ];
    let vertices = vec![
        Coord2(45.0, 0.0), Coord2(65.0, 0.0), Coord2(65.0, 40.0),
        Coord2(100.0, 40.0), Coord2(100.0, 60.0), Coord2(65.0, 60.0),
        Coord2(65.0, 100.0), Coord2(45.0, 100.0), Coord2(45.0, 60.0),
        Coord2(0.0, 60.0), Coord2(0.0, 40.0), Coord2(45.0, 40.0),
    ];
    let topology_samples = [
        (55, 20), (55, 80), (20, 50), (85, 50), (55, 50),
        (20, 20), (80, 80), (45, 40), (65, 40), (65, 60),
        (45, 60), (55, 0), (0, 50),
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

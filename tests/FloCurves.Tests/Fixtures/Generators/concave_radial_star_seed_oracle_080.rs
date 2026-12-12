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
        collisions.sort_by(|a,b| a.0.partial_cmp(&b.0).unwrap());
        collisions.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn main() {
    let cases = [
        ("center", Coord2(50.0, 50.0)),
        ("east_lobe", Coord2(88.0, 50.0)),
        ("north_lobe", Coord2(50.0, 10.0)),
        ("northeast_lobe", Coord2(80.0, 20.0)),
        ("northwest_lobe", Coord2(20.0, 20.0)),
        ("west_lobe", Coord2(10.0, 50.0)),
        ("southeast_lobe", Coord2(80.0, 80.0)),
        ("south_lobe", Coord2(50.0, 90.0)),
        ("south_west_lobe", Coord2(20.0, 82.0)),
        ("reflex_1", Coord2(62.0, 31.0)),
        ("reflex_2", Coord2(72.0, 45.0)),
        ("reflex_3", Coord2(69.0, 61.0)),
        ("reflex_4", Coord2(57.0, 72.0)),
        ("reflex_5", Coord2(40.0, 70.0)),
        ("reflex_6", Coord2(31.0, 60.0)),
        ("reflex_7", Coord2(31.0, 42.0)),
        ("reflex_8", Coord2(43.0, 29.0)),
        ("near_reflex_1_a", Coord2(62.001, 31.001)),
        ("near_reflex_1_b", Coord2(61.999, 30.999)),
        ("outside_east", Coord2(99.0, 50.0)),
        ("outer_vertex_north", Coord2(50.0, 5.0)),
    ];
    let vertices = vec![
        Coord2(50.0, 5.0), Coord2(62.0, 31.0), Coord2(88.0, 20.0), Coord2(72.0, 45.0),
        Coord2(96.0, 53.0), Coord2(69.0, 61.0), Coord2(82.0, 88.0), Coord2(57.0, 72.0),
        Coord2(48.0, 97.0), Coord2(40.0, 70.0), Coord2(15.0, 85.0), Coord2(31.0, 60.0),
        Coord2(4.0, 50.0), Coord2(31.0, 42.0), Coord2(18.0, 15.0), Coord2(43.0, 29.0),
    ];
    let topology_samples = [(50, 50), (88, 50), (80, 20), (50, 10), (20, 20), (10, 50), (20, 82), (50, 90), (80, 80), (62, 31), (72, 45),
        (69, 61), (57, 72), (40, 70), (31, 60), (31, 42), (43, 29), (99, 50), (50, 5)];
    let settings = FillSettings::default();
    for (name, seed) in cases {
        match flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
            seed, &settings, polygon_ray_cast(vertices.clone())) {
            None => println!("case,{name},{:.17},{:.17},none", seed.0, seed.1),
            Some(paths) => {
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
    }
}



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
        ("body_center", Coord2(50.0, 20.0)),
        ("left_region", Coord2(10.0, 50.0)),
        ("right_region", Coord2(90.0, 50.0)),
        ("left_upper", Coord2(30.0, 95.0)),
        ("right_upper", Coord2(75.0, 95.0)),
        ("notch_exterior", Coord2(50.0, 95.0)),
        ("near_notch_inside", Coord2(64.0, 74.0)),
        ("near_notch_outside", Coord2(62.0, 74.0)),
        ("near_left_reflex_inside", Coord2(39.0, 66.0)),
        ("near_left_reflex_outside", Coord2(40.0, 64.0)),
        ("left_top_edge", Coord2(24.0, 99.0)),
        ("right_top_edge", Coord2(76.0, 99.0)),
        ("exact_notch_left", Coord2(63.0, 73.0)),
        ("exact_notch_peak", Coord2(53.0, 90.0)),
        ("exact_notch_right", Coord2(40.0, 65.0)),
        ("exact_notch_mouth", Coord2(75.0, 100.0)),
        ("bottom_edge", Coord2(50.0, 0.0)),
        ("right_edge", Coord2(100.0, 50.0)),
        ("outside_left", Coord2(-1.0, 50.0)),
    ];
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 100.0),
        Coord2(75.0, 100.0), Coord2(63.0, 73.0), Coord2(53.0, 90.0),
        Coord2(40.0, 65.0), Coord2(25.0, 100.0), Coord2(0.0, 100.0),
    ];
    let topology_samples = [(50, 20), (10, 50), (90, 50), (30, 95), (75, 95), (50, 95),
        (64, 74), (62, 74), (39, 66), (40, 64), (24, 99), (76, 99)];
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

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
        let mut hits = Vec::new();
        for index in 0..vertices.len() {
            let start = vertices[index];
            let edge = vertices[(index + 1) % vertices.len()] - start;
            let delta = start - from;
            let determinant = ray.0 * edge.1 - ray.1 * edge.0;
            if determinant.abs() < 1.0e-12 { continue; }
            let ray_position = (delta.0 * edge.1 - delta.1 * edge.0) / determinant;
            let edge_position = (delta.0 * ray.1 - delta.1 * ray.0) / determinant;
            if edge_position < -1.0e-12 || edge_position > 1.0 + 1.0e-12 { continue; }
            hits.push((ray_position, RayCollision::new(from + ray * ray_position, index)));
        }
        hits.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
        hits.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn main() {
    let cases = [
        ("center", Coord2(50.0, 50.0)),
        ("east_lobe", Coord2(84.0, 50.0)),
        ("northwest_lobe", Coord2(41.0, 69.0)),
        ("southwest_lobe", Coord2(30.0, 20.0)),
        ("reflex_northeast", Coord2(60.0, 68.0)),
        ("reflex_west", Coord2(33.0, 50.0)),
        ("reflex_southeast", Coord2(60.0, 32.0)),
        ("near_ne_inside", Coord2(58.0, 63.0)),
        ("near_ne_outside", Coord2(62.0, 72.0)),
        ("near_west_inside", Coord2(36.0, 50.0)),
        ("near_west_outside", Coord2(31.0, 50.0)),
        ("near_se_inside", Coord2(57.0, 36.0)),
        ("near_se_outside", Coord2(63.0, 28.0)),
        ("outside_east", Coord2(101.0, 50.0)),
        ("outer_vertex_east", Coord2(100.0, 50.0)),
    ];
    let vertices = vec![
        Coord2(100.0, 50.0), Coord2(60.0, 68.0), Coord2(30.0, 88.0),
        Coord2(33.0, 50.0), Coord2(18.0, 3.0), Coord2(60.0, 32.0),
    ];
    let topology = [
        (50, 50), (84, 50), (41, 69), (30, 20), (60, 68), (33, 50), (60, 32),
        (58, 63), (62, 72), (36, 50), (31, 50), (57, 36), (63, 28), (101, 50), (100, 50),
    ];
    for (name, seed) in cases {
        match flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
            seed, &FillSettings::default(), polygon_ray_cast(vertices.clone())) {
            None => println!("case,{name},{:.17},{:.17},none", seed.0, seed.1),
            Some(paths) => {
                println!("case,{name},{:.17},{:.17},{}", seed.0, seed.1, paths.len());
                for (path_index, path) in paths.iter().enumerate() {
                    let curves = path.to_curves::<Curve<Coord2>>();
                    println!("path,{name},{path_index},{}", curves.len());
                    for (curve_index, curve) in curves.iter().enumerate() {
                        let start = curve.start_point();
                        let (control_1, control_2) = curve.control_points();
                        let end = curve.end_point();
                        println!("curve,{name},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                            start.0, start.1, control_1.0, control_1.1, control_2.0, control_2.1, end.0, end.1);
                    }
                }
                let contour = PathContour::from_path(paths, ContourSize(101, 101));
                for &(x, y) in &topology {
                    println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
                }
            }
        }
    }
}

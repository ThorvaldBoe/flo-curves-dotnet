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
        ("interior", Coord2(20.0, 20.0)),
        ("reflex_vertical", Coord2(39.999, 40.001)),
        ("reflex_horizontal", Coord2(40.001, 39.999)),
        ("outer_corner", Coord2(1.0, 1.0)),
        ("outer_edge", Coord2(99.0, 1.0)),
        ("upper_arm", Coord2(39.0, 99.0)),
        ("outer_vertex", Coord2(0.0, 0.0)),
        ("bottom_edge", Coord2(50.0, 0.0)),
        ("right_edge", Coord2(100.0, 20.0)),
        ("reflex_corner", Coord2(40.0, 40.0)),
        ("concave_vertical_edge", Coord2(40.0, 70.0)),
        ("concave_horizontal_edge", Coord2(70.0, 40.0)),
        ("upper_outer_vertex", Coord2(40.0, 100.0)),
        ("outside_left", Coord2(-1.0, 50.0)),
        ("notch_outside", Coord2(60.0, 60.0)),
        ("outside_right", Coord2(101.0, 20.0)),
        ("outside_above", Coord2(20.0, 101.0)),
    ];
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 40.0),
        Coord2(40.0, 40.0), Coord2(40.0, 100.0), Coord2(0.0, 100.0),
    ];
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
                let contour = PathContour::from_path(paths.clone(), ContourSize(101, 101));
                for &(x, y) in &[(20,20),(80,20),(20,80),(80,80),(39,39),(41,41),(50,50)] {
                    println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x,y)));
                }
            }
        }
    }
}

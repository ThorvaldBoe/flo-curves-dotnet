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
        ("inner_end", Coord2(60.0, 62.0)),
        ("first_arm", Coord2(60.0, 75.0)),
        ("inner_turn", Coord2(45.0, 90.0)),
        ("left_leg", Coord2(30.0, 60.0)),
        ("middle_arm", Coord2(60.0, 30.0)),
        ("right_leg", Coord2(90.0, 70.0)),
        ("outer_arm", Coord2(50.0, 110.0)),
        ("outer_bottom_arm", Coord2(60.0, 10.0)),
        ("reflex_inner", Coord2(25.0, 25.0)),
        ("reflex_outer", Coord2(85.0, 35.0)),
        ("near_wall_inside", Coord2(29.0, 60.0)),
        ("near_wall_outside", Coord2(24.0, 60.0)),
        ("start_cap", Coord2(60.0, 60.0)),
        ("outside", Coord2(121.0, 60.0)),
    ];
    let vertices = vec![
        Coord2(65.0,60.0), Coord2(65.0,95.0), Coord2(25.0,95.0), Coord2(25.0,25.0),
        Coord2(95.0,25.0), Coord2(95.0,115.0), Coord2(5.0,115.0), Coord2(5.0,5.0),
        Coord2(115.0,5.0), Coord2(115.0,15.0), Coord2(15.0,15.0), Coord2(15.0,105.0),
        Coord2(85.0,105.0), Coord2(85.0,35.0), Coord2(35.0,35.0), Coord2(35.0,85.0),
        Coord2(60.0,85.0), Coord2(60.0,60.0),
    ];
    let topology_samples = [
        (60,70),(45,90),(30,60),(60,30),(90,70),(50,110),(60,10),
        (40,50),(100,60),(15,60),(60,60),(0,60),(120,120),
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
                            start.0,start.1,control_1.0,control_1.1,control_2.0,control_2.1,end.0,end.1);
                    }
                }
                let contour = PathContour::from_path(paths, ContourSize(121,121));
                for &(x,y) in &topology_samples {
                    println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour,ContourPosition(x,y)));
                }
            }
        }
    }
}

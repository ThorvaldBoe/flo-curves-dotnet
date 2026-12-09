use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::Curve;
use flo_curves::geo::Coord2;
use flo_curves::BezierCurve;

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
        collisions.sort_by(|a,b| a.0.partial_cmp(&b.0).unwrap());
        collisions.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn main() {
    let cases = [
        ("zero", 0.0),
        ("below_default", f64::from_bits(0x3FDF_FFFF_FFFF_FFFF)),
        ("default", 0.5),
        ("above_default", f64::from_bits(0x3FE0_0000_0000_0001)),
        ("positive_infinity", f64::INFINITY),
    ];
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 40.0),
        Coord2(40.0, 40.0), Coord2(40.0, 100.0), Coord2(0.0, 100.0),
    ];

    for (name, fit_error) in cases {
        let settings = FillSettings::default().with_fit_error(fit_error);
        match flood_fill_concave::<SimpleBezierPath, Coord2, usize, _, _>(
            Coord2(20.0, 20.0), &settings, polygon_ray_cast(vertices.clone())) {
            None => println!("case,{name},none"),
            Some(paths) => {
                println!("case,{name},{}", paths.len());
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
            }
        }
    }
}

use flo_curves::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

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
        ("negative", Some(-5.0)),
        ("zero", Some(0.0)),
        ("nan", Some(f64::NAN)),
        ("positive_infinity", Some(f64::INFINITY)),
        ("negative_infinity", Some(f64::NEG_INFINITY)),
        ("none", None),
    ];

    for (name, minimum_gap) in cases {
        let width = 4.9;
        let left = 100.0 - width / 2.0;
        let right = 100.0 + width / 2.0;
        let vertices = vec![
            Coord2(0.0,0.0), Coord2(200.0,0.0), Coord2(200.0,38.0), Coord2(right,38.0),
            Coord2(right,76.0), Coord2(200.0,76.0), Coord2(200.0,120.0), Coord2(0.0,120.0),
            Coord2(0.0,80.0), Coord2(left,80.0), Coord2(left,44.0), Coord2(0.0,44.0)
        ];
        let settings = FillSettings::default().with_min_gap(minimum_gap);
        let paths = flood_fill_concave::<SimpleBezierPath,_,_,_,_>(Coord2(100.0,20.0), &settings,
            polygon_ray_cast(vertices)).expect("concave fill returned None");
        println!("case,{name},{}", paths.len());
        let contour = PathContour::from_path(paths, ContourSize(201,121));
        for (x,y) in [(10,20),(100,20),(190,20),(10,60),(50,60),(97,60),(98,60),(100,60),(102,60),(103,60),(150,60),(190,60),(10,100),(100,100),(190,100)] {
            println!("topology,{name},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x,y)));
        }
    }
}

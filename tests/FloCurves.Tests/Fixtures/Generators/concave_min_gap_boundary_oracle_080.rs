use flo_curves::*;
use flo_curves::bezier::*;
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

fn emit(id: usize, width: f64, min_gap: Option<f64>) {
    let left = 100.0 - width / 2.0;
    let right = 100.0 + width / 2.0;
    let vertices = vec![
        Coord2(0.0,0.0), Coord2(200.0,0.0), Coord2(200.0,38.0), Coord2(right,38.0),
        Coord2(right,76.0), Coord2(200.0,76.0), Coord2(200.0,120.0), Coord2(0.0,120.0),
        Coord2(0.0,80.0), Coord2(left,80.0), Coord2(left,44.0), Coord2(0.0,44.0)
    ];
    let settings = FillSettings::default().with_min_gap(min_gap);
    let paths = flood_fill_concave::<SimpleBezierPath,_,_,_,_>(Coord2(100.0,20.0), &settings,
        polygon_ray_cast(vertices)).expect("concave fill returned None");
    println!("case,{id},{width:.17},{min_gap:?},{}",paths.len());
    for (pi,path) in paths.iter().enumerate() {
        let curves=path.to_curves::<Curve<Coord2>>();
        println!("path,{pi},{}",curves.len());
        for (ci,c) in curves.iter().enumerate() {
            println!("curve,{pi},{ci},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                c.start_point().0,c.start_point().1,c.control_points().0.0,c.control_points().0.1,
                c.control_points().1.0,c.control_points().1.1,c.end_point().0,c.end_point().1);
        }
    }
    let contour=PathContour::from_path(paths,ContourSize(201,121));
    for (x,y) in [(10,20),(100,20),(190,20),(10,60),(50,60),(97,60),(98,60),(100,60),(102,60),(103,60),(150,60),(190,60),(10,100),(100,100),(190,100)] {
        println!("topology,{x},{y},{}",contour_point_is_inside(&contour,ContourPosition(x,y)));
    }
}
fn main(){
    for (id,width,gap) in [(0,4.9,Some(5.0)),(1,5.0,Some(5.0)),(2,5.1,Some(5.0)),
                           (3,4.9,None),(4,5.1,None)] { emit(id,width,gap); }
}

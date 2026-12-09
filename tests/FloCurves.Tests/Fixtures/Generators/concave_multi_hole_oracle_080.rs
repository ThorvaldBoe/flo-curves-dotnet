use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

fn ray_cast(loops: &[Vec<Coord2>], from: Coord2, to: Coord2) -> Vec<RayCollision<Coord2, usize>> {
    let ray = to - from;
    let mut collisions = Vec::new();
    let mut edge_id = 0;
    for vertices in loops {
        for index in 0..vertices.len() {
            let start = vertices[index];
            let edge = vertices[(index + 1) % vertices.len()] - start;
            let delta = start - from;
            let determinant = ray.0 * edge.1 - ray.1 * edge.0;
            if determinant.abs() >= 1.0e-12 {
                let ray_position = (delta.0 * edge.1 - delta.1 * edge.0) / determinant;
                let edge_position = (delta.0 * ray.1 - delta.1 * ray.0) / determinant;
                if edge_position >= -1.0e-12 && edge_position <= 1.0 + 1.0e-12 {
                    collisions.push((ray_position, RayCollision::new(from + ray * ray_position, edge_id)));
                }
            }
            edge_id += 1;
        }
    }
    collisions.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
    collisions.into_iter().map(|(_, hit)| hit).collect()
}

fn main() {
    let loops = vec![
        vec![Coord2(0.0,0.0),Coord2(190.0,0.0),Coord2(190.0,145.0),Coord2(155.0,142.0),Coord2(152.0,90.0),Coord2(129.0,88.0),Coord2(126.0,143.0),Coord2(82.0,146.0),Coord2(79.0,78.0),Coord2(52.0,75.0),Coord2(49.0,147.0),Coord2(0.0,150.0)],
        vec![Coord2(89.0,23.0),Coord2(104.0,25.0),Coord2(108.0,35.0),Coord2(99.0,42.0),Coord2(88.0,37.0)],
        vec![Coord2(151.0,35.0),Coord2(168.0,29.0),Coord2(177.0,39.0),Coord2(172.0,53.0),Coord2(158.0,55.0),Coord2(148.0,46.0)],
    ];
    let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(Coord2(25.0, 50.0), &FillSettings::default(), |from, to| ray_cast(&loops, from, to)).expect("None");
    println!("case,0,{}", paths.len());
    for (path_i,path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{path_i},{}", curves.len());
        for (curve_i,c) in curves.iter().enumerate() {
            println!("curve,{path_i},{curve_i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", c.start_point().0,c.start_point().1,c.control_points().0.0,c.control_points().0.1,c.control_points().1.0,c.control_points().1.1,c.end_point().0,c.end_point().1);
        }
    }
    let contour = PathContour::from_path(paths, ContourSize(191,151));
    for &(x,y) in &[(25,50),(95,30),(160,42),(60,120),(90,110),(140,110),(180,70),(10,140)] {
        println!("topology,{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x,y)));
    }
}

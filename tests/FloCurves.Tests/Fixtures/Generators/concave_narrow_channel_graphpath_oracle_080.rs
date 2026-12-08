use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;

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

        collisions.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
        collisions.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn main() {
    let vertices = vec![
        Coord2(0.0, 0.0), Coord2(120.0, 0.0), Coord2(120.0, 120.0), Coord2(65.0, 120.0),
        Coord2(65.0, 5.0), Coord2(55.0, 5.0), Coord2(55.0, 120.0), Coord2(0.0, 120.0),
    ];
    let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
        Coord2(30.0, 60.0), &FillSettings::default(), polygon_ray_cast(vertices))
        .expect("concave fill returned None");
    let graph = GraphPath::from_merged_paths(paths.iter().enumerate().map(|(index, path)| (path, index as i32)));

    println!("fill_paths,{}", paths.len());
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
    }
    for edge in graph.all_edges() {
        let (control1, control2) = edge.control_points();
        println!("edge,{},{},{:?},{},{:.17},{:.17},{:.17},{:.17}",
            edge.start_point_index(), edge.end_point_index(), edge.kind(), edge.label(),
            control1.0, control1.1, control2.0, control2.1);
    }
}

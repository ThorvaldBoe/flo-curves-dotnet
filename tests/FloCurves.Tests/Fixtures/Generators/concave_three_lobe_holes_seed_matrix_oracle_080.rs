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

fn emit_case(case_id: usize, seed: Coord2, loops: &[Vec<Coord2>]) {
    let case_key = format!("seed-{case_id:02}");
    let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
        seed, &FillSettings::default(), |from, to| ray_cast(loops, from, to));
    let Some(paths) = paths else {
        println!("case,{case_key},none,{:.17},{:.17}", seed.0, seed.1);
        return;
    };
    println!("case,{case_key},{},{:.17},{:.17}", paths.len(), seed.0, seed.1);
    for (path_index, path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{case_key},{path_index},{}", curves.len());
        for (curve_index, curve) in curves.iter().enumerate() {
            println!("curve,{case_key},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                curve.start_point().0, curve.start_point().1,
                curve.control_points().0.0, curve.control_points().0.1,
                curve.control_points().1.0, curve.control_points().1.1,
                curve.end_point().0, curve.end_point().1);
        }
    }

    let graph = GraphPath::from_merged_paths(paths.iter().enumerate().map(|(index, path)| (path, index as i32)));
    println!("graph_counts,{case_key},{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("graph_point,{case_key},{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("graph_edge,{case_key},{point_index},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind());
        }
    }

    let contour = PathContour::from_path(paths, ContourSize(231, 171));
    for &(x, y) in &[(22,55),(100,20),(166,20),(122,148),(21,83),(100,150),(100,80),(210,80),(15,150),(60,20),(230,80)] {
        println!("topology,{case_key},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
    }
}

fn main() {
    let loops = vec![
        vec![Coord2(0.0,0.0),Coord2(220.0,0.0),Coord2(220.0,42.0),Coord2(48.0,42.0),Coord2(48.0,128.0),Coord2(220.0,128.0),Coord2(220.0,170.0),Coord2(0.0,170.0)],
        vec![Coord2(155.0,10.0),Coord2(173.0,8.0),Coord2(184.0,17.0),Coord2(180.0,31.0),Coord2(162.0,35.0),Coord2(149.0,24.0)],
        vec![Coord2(119.0,137.0),Coord2(132.0,134.0),Coord2(143.0,143.0),Coord2(138.0,157.0),Coord2(122.0,162.0),Coord2(109.0,151.0)],
        vec![Coord2(12.0,70.0),Coord2(27.0,67.0),Coord2(36.0,78.0),Coord2(32.0,94.0),Coord2(18.0,99.0),Coord2(9.0,85.0)],
    ];
    let seeds = [
        Coord2(22.0,55.0),
        Coord2(22.0,115.0),
        Coord2(47.0,120.0),
        Coord2(5.0,85.0),
        Coord2(60.0,20.0),
        Coord2(100.0,20.0),
        Coord2(210.0,20.0),
        Coord2(160.0,39.0),
        Coord2(120.0,130.0),
        Coord2(200.0,150.0),
        Coord2(20.0,150.0),
        Coord2(40.0,68.0),
        Coord2(48.0,42.0),
        Coord2(48.0,128.0),
        Coord2(220.0,42.0),
        Coord2(220.0,128.0),
        Coord2(0.0,0.0),
        Coord2(155.0,10.0),
        Coord2(100.0,80.0),
        Coord2(230.0,80.0),
        Coord2(167.0,21.0),
        Coord2(127.0,148.0),
        Coord2(22.0,83.0),
    ];
    for (case_id, seed) in seeds.iter().copied().enumerate() {
        emit_case(case_id, seed, &loops);
    }
}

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

fn emit(case: &str, paths: &[SimpleBezierPath]) {
    println!("case,{case},{}", paths.len());
    for (path_index, path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{case},{path_index},{}", curves.len());
        for (curve_index, curve) in curves.iter().enumerate() {
            let (control1, control2) = curve.control_points();
            println!("curve,{case},{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                curve.start_point().0, curve.start_point().1, control1.0, control1.1,
                control2.0, control2.1, curve.end_point().0, curve.end_point().1);
        }
    }
    let graph = GraphPath::from_merged_paths(paths.iter().enumerate().map(|(index, path)| (path, index as i32)));
    println!("graph_counts,{case},{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("graph_point,{case},{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("graph_edge,{case},{},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                point_index, edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind());
        }
    }
    let contour = PathContour::from_path(paths.to_vec(), ContourSize(191, 151));
    for &(x, y) in &[(25,50),(98,32),(118,32),(140,30),(100,80),(180,70)] {
        println!("topology,{case},{x},{y},{}", contour_point_is_inside(&contour, ContourPosition(x, y)));
    }
}

fn main() {
    let gap = 0.00001;
    let outer = vec![
        Coord2(0.0,0.0), Coord2(190.0,0.0), Coord2(190.0,145.0), Coord2(155.0,142.0),
        Coord2(152.0,90.0), Coord2(129.0,88.0), Coord2(126.0,143.0), Coord2(82.0,146.0),
        Coord2(79.0,78.0), Coord2(52.0,75.0), Coord2(49.0,147.0), Coord2(0.0,150.0),
    ];
    let hole_a = vec![Coord2(89.0,23.0), Coord2(104.0,25.0), Coord2(108.0,35.0), Coord2(99.0,42.0), Coord2(88.0,37.0)];
    let hole_b = hole_a.iter().map(|point| Coord2(point.0 + 20.0 + gap, point.1)).collect::<Vec<_>>();
    let seeds = [
        ("filled-left", Coord2(25.0,50.0)),
        ("hole-a", Coord2(98.0,32.0)),
        ("hole-b", Coord2(118.0 + gap,32.0)),
        ("between-holes", Coord2(107.4 + gap / 2.0,32.0)),
        ("hole-a-vertex", Coord2(108.0,35.0)),
        ("hole-b-vertex", Coord2(128.0 + gap,35.0)),
        ("above-holes", Coord2(108.0 + gap / 2.0,48.0)),
    ];
    for order in ["ab", "ba"] {
        let loops = if order == "ab" {
            vec![outer.clone(), hole_a.clone(), hole_b.clone()]
        } else {
            vec![outer.clone(), hole_b.clone(), hole_a.clone()]
        };
        for (seed_name, seed) in seeds {
            let case = format!("gap-1e-5-{order}-{seed_name}");
            let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
                seed, &FillSettings::default(), |from, to| ray_cast(&loops, from, to)).expect("fill result");
            emit(&case, &paths);
        }
    }
}

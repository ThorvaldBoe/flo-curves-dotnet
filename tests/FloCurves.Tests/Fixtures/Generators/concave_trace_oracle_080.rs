// Generates ordered TraceOutlineConcave output from flo_curves 0.8.0 source
// commit 59e235e20cf1d2de919d257a9eead53f49671128. The C-shaped polygon and
// center match case 0 in PathConcaveFillIrregularV080Tests.cs. The sparse case
// drops rays whose normalized direction is in [0, 0.3) radians.
use flo_curves::*;
use flo_curves::bezier::path::algorithms::*;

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
        collisions.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
        collisions.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn vertices() -> Vec<Coord2> {
    vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 20.0), Coord2(25.0, 20.0),
        Coord2(25.0, 80.0), Coord2(100.0, 80.0), Coord2(100.0, 100.0), Coord2(0.0, 100.0),
    ]
}

fn emit(name: &str, cast: impl Fn(Coord2, Coord2) -> Vec<RayCollision<Coord2, usize>>) {
    let hits = trace_outline_concave(Coord2(12.0, 50.0), &FillSettings::default(), cast);
    println!("case,{name},{}", hits.len());
    for (index, hit) in hits.iter().enumerate() {
        let what = hit.what.map(|item| format!("Some:{item}")).unwrap_or_else(|| "None".to_string());
        println!("hit,{index},{:.17},{:.17},{what}", hit.position.0, hit.position.1);
    }
}

fn main() {
    emit("complete", polygon_ray_cast(vertices()));
    let polygon = polygon_ray_cast(vertices());
    emit("sparse", move |from, to| {
        let ray = to - from;
        let angle = ray.1.atan2(ray.0).rem_euclid(std::f64::consts::TAU);
        if angle < 0.3 { Vec::new() } else { polygon(from, to) }
    });
}

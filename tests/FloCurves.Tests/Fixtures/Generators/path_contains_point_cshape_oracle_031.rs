use flo_curves::*;
use flo_curves::bezier::path::path_contains_point;

fn line_segment(start: Coord2, end: Coord2) -> (Coord2, Coord2, Coord2) {
    let delta = end - start;
    (start + delta * (1.0/3.0), start + delta * (2.0/3.0), end)
}

fn main() {
    // Same polygon as concave_irregular_polygons_oracle_080.rs case 0, represented as line cubics.
    let vertices = [
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 20.0), Coord2(25.0, 20.0),
        Coord2(25.0, 80.0), Coord2(100.0, 80.0), Coord2(100.0, 100.0), Coord2(0.0, 100.0),
    ];
    let segments = (0..vertices.len())
        .map(|index| line_segment(vertices[index], vertices[(index + 1) % vertices.len()]))
        .collect::<Vec<_>>();
    let path = (vertices[0], segments);

    for (x, y) in [(10.0, 20.0), (50.0, 20.0), (90.0, 20.0),
                   (10.0, 80.0), (50.0, 80.0), (90.0, 80.0)] {
        println!("point,{x:.0},{y:.0},{}", path_contains_point(&path, &Coord2(x, y)));
    }
}

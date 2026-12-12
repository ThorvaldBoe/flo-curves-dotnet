use flo_curves::*;
use flo_curves::bezier::path::path_contains_point;

fn main() {
    // Match tests/bezier/path/point.rs exactly: every segment lies on one square edge.
    let path = (Coord2(1.0, 2.0), vec![
        (Coord2(3.0, 2.0), Coord2(6.0, 2.0), Coord2(9.0, 2.0)),
        (Coord2(9.0, 4.0), Coord2(9.0, 6.0), Coord2(9.0, 8.0)),
        (Coord2(6.0, 8.0), Coord2(3.0, 8.0), Coord2(1.0, 8.0)),
        (Coord2(1.0, 6.0), Coord2(1.0, 4.0), Coord2(1.0, 2.0)),
    ]);
    let epsilon = 1.0e-9;
    let points = [
        (1.0, 2.0), (9.0, 2.0), (9.0, 8.0), (1.0, 8.0),
        // Top and right edge interiors complement the existing bottom/left edge checks.
        (9.0, 5.0), (5.0, 8.0),
        (5.0, 2.0 + epsilon), (5.0, 2.0 - epsilon),
        (5.0, 8.0 - epsilon), (5.0, 8.0 + epsilon),
        (1.0 + epsilon, 5.0), (1.0 - epsilon, 5.0),
        (9.0 - epsilon, 5.0), (9.0 + epsilon, 5.0),
    ];

    for (x, y) in points {
        println!("point,{x:.17},{y:.17},{}", path_contains_point(&path, &Coord2(x, y)));
    }
}

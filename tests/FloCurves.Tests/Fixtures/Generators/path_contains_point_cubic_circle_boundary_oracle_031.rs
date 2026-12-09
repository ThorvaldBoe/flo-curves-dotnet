use flo_curves::*;
use flo_curves::bezier::path::path_contains_point;

fn main() {
    // Exact cubic controls used by ContainsPointsInCubicCircleApproximationAndRejectsExteriorPoints.
    let handle = 2.2091389993231738;
    let path = (Coord2(9.0, 5.0), vec![
        (Coord2(9.0, 5.0 + handle), Coord2(5.0 + handle, 9.0), Coord2(5.0, 9.0)),
        (Coord2(5.0 - handle, 9.0), Coord2(1.0, 5.0 + handle), Coord2(1.0, 5.0)),
        (Coord2(1.0, 5.0 - handle), Coord2(5.0 - handle, 1.0), Coord2(5.0, 1.0)),
        (Coord2(5.0 + handle, 1.0), Coord2(9.0, 5.0 - handle), Coord2(9.0, 5.0)),
    ]);

    let epsilon = 1.0e-9;
    let diagonal = 7.0 + 0.375 * handle;
    let opposite_diagonal = 10.0 - diagonal;
    let diagonal_offset = epsilon / 2.0_f64.sqrt();
    let points = [
        (9.0, 5.0), (9.0 - epsilon, 5.0), (9.0 + epsilon, 5.0),
        (5.0, 9.0), (5.0, 9.0 - epsilon), (5.0, 9.0 + epsilon),
        (1.0, 5.0), (1.0 + epsilon, 5.0), (1.0 - epsilon, 5.0),
        (5.0, 1.0), (5.0, 1.0 + epsilon), (5.0, 1.0 - epsilon),
        (diagonal, diagonal),
        (diagonal - diagonal_offset, diagonal - diagonal_offset),
        (diagonal + diagonal_offset, diagonal + diagonal_offset),
        (opposite_diagonal, diagonal),
        (opposite_diagonal + diagonal_offset, diagonal - diagonal_offset),
        (opposite_diagonal - diagonal_offset, diagonal + diagonal_offset),
        (opposite_diagonal, opposite_diagonal),
        (opposite_diagonal + diagonal_offset, opposite_diagonal + diagonal_offset),
        (opposite_diagonal - diagonal_offset, opposite_diagonal - diagonal_offset),
        (diagonal, opposite_diagonal),
        (diagonal - diagonal_offset, opposite_diagonal + diagonal_offset),
        (diagonal + diagonal_offset, opposite_diagonal - diagonal_offset),
    ];

    for (x, y) in points {
        println!("point,{x:.17},{y:.17},{}", path_contains_point(&path, &Coord2(x, y)));
    }
}

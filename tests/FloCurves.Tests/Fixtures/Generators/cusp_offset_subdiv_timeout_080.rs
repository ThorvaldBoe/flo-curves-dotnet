// Exact flo_curves 0.8.0 archive probe for the interior cusp.
// Run this executable under an external process timeout: this baseline call did not return within 10 seconds.
use flo_curves::bezier::*;
use flo_curves::Coord2;

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(1.0, 0.0), Coord2(1.0, 0.0)),
        Coord2(0.0, 0.0),
    );
    let output = offset_lms_subdivisions(
        &curve,
        |t| 3.0 + 14.0 * t,
        |_| 0.0,
        &SubdivisionOffsetOptions::default(),
    );
    match output {
        None => println!("none"),
        Some(curves) => println!("some:{}", curves.len()),
    }
}

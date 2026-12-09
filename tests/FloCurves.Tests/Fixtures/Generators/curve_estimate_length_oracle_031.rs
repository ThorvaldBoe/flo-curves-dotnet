use flo_curves::bezier::*;
use flo_curves::Coord2;

fn main() {
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(1.0, 3.0), Coord2(3.0, -2.0)),
        Coord2(4.0, 1.0),
    );
    let point = Curve::from_points(
        Coord2(2.0, -1.0),
        (Coord2(2.0, -1.0), Coord2(2.0, -1.0)),
        Coord2(2.0, -1.0),
    );

    println!("case,max_t,length");
    for (name, max_t) in [
        ("zero", 0.0),
        ("partial", 0.5),
        ("unit", 1.0),
        ("above_unit", 1.5),
        ("negative", -0.5),
    ] {
        println!("{name},{max_t:.17},{:.17}", curve.estimate_length(max_t));
    }
    println!("degenerate,1.00000000000000000,{:.17}", point.estimate_length(1.0));
}

use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

fn main() {
    let limit = 0.05_f64;
    let offsets = [
        ("below", f64::from_bits(limit.to_bits() - 1)),
        ("exact", limit),
        ("above", f64::from_bits(limit.to_bits() + 1)),
    ];
    let curve: Curve<Coord2> = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(1.0 / 3.0, 0.0), Coord2(2.0 / 3.0, 0.0)),
        Coord2(1.0, 0.0),
    );

    println!("offset_name,offset,query_t,query_x,query_y,rust_t");
    for (name, offset) in offsets {
        let query_t = 0.5;
        let query = Coord2(query_t, offset);
        let result = curve.t_for_point(&query)
            .map(|value| format!("{value:.17e}"))
            .unwrap_or_else(|| "none".to_string());
        println!(
            "{name},{offset:.17e},{query_t:.17e},{:.17e},{:.17e},{result}",
            query.0, query.1
        );
    }
}

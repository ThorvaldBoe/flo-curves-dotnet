use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

fn fmt(value: f64) -> String {
    format!("{value:.17e}")
}

fn main() {
    // The base cubic has the exact crossing B(0.2) = B(0.8). Moving the first
    // control point vertically separates those branches by 0.288 * |delta|.
    let base = [
        Coord2(0.0, 0.0),
        Coord2(-46.0 / 75.0, -17.0 / 75.0),
        Coord2(-67.0 / 75.0, -59.0 / 75.0),
        Coord2(4.0 / 25.0, 8.0 / 25.0),
    ];

    println!("delta,query_t,query_x,query_y,earlier_branch_distance,rust_t");
    for delta in [0.17, -0.17, 0.18, -0.18] {
        let control1 = Coord2(base[1].0, base[1].1 + delta);
        let curve: Curve<Coord2> =
            Curve::from_points(base[0], (control1, base[2]), base[3]);
        let query_t = 0.8;
        let query = curve.point_at_pos(query_t);
        let earlier_branch = curve.point_at_pos(0.2);
        let dx = query.0 - earlier_branch.0;
        let dy = query.1 - earlier_branch.1;
        let distance = (dx * dx + dy * dy).sqrt();
        let result = curve.t_for_point(&query)
            .map(fmt)
            .unwrap_or_else(|| "none".to_string());

        println!(
            "{},{},{},{},{},{}",
            fmt(delta), fmt(query_t), fmt(query.0), fmt(query.1), fmt(distance), result
        );
    }
}

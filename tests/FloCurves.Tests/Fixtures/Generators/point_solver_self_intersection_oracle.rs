use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

fn fmt(value: f64) -> String {
    format!("{value:.17e}")
}

fn main() {
    // This cubic is constructed so B(1/5) = B(4/5), producing one known loop crossing.
    let base = [
        Coord2(0.0, 0.0),
        Coord2(-46.0 / 75.0, -17.0 / 75.0),
        Coord2(-67.0 / 75.0, -59.0 / 75.0),
        Coord2(4.0 / 25.0, 8.0 / 25.0),
    ];
    let parameters = [0.2, 0.8];
    println!("profile,t,target_x,target_y,rust_t");

    for profile in 0..4 {
        let mut points = base;
        if profile == 3 {
            points.reverse();
        }
        let points = points.map(|point| match profile {
            0 | 3 => point,
            1 => Coord2(point.0 + 1.0e6, point.1 - 2.0e6),
            2 => Coord2(-point.1, point.0),
            _ => unreachable!(),
        });
        let curve: Curve<Coord2> = Curve::from_points(points[0], (points[1], points[2]), points[3]);
        for t in parameters {
            let target = curve.point_at_pos(t);
            let solved = curve.t_for_point(&target);
            let output = solved.map(fmt).unwrap_or_else(|| "none".to_string());
            println!("{profile},{},{},{},{}", fmt(t), fmt(target.0), fmt(target.1), output);
        }
    }
}

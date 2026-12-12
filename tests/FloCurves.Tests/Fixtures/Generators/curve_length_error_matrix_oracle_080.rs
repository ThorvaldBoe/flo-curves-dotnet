use flo_curves::bezier::*;
use flo_curves::Coord2;

fn s_curve(scale: f64, tx: f64, ty: f64) -> Curve<Coord2> {
    Curve::from_points(
        Coord2(tx, ty),
        (Coord2(tx, ty + 10.0 * scale), Coord2(tx + 10.0 * scale, ty - 10.0 * scale)),
        Coord2(tx + 10.0 * scale, ty),
    )
}

fn main() {
    let point = Curve::from_points(Coord2(3.0, 4.0), (Coord2(3.0, 4.0), Coord2(3.0, 4.0)), Coord2(3.0, 4.0));
    let tiny = s_curve(1e-8, 0.0, 0.0);
    let translated = s_curve(1e3, 1e9, -2e9);
    let mut cases = Vec::new();
    for error in [1000.0, 10.0, 0.5, 0.01, 1e-4] {
        cases.push((0, s_curve(1.0, 0.0, 0.0), error));
    }
    cases.push((1, s_curve(1.0, 0.0, 0.0).reversed(), 0.01));
    cases.push((2, point, 0.1));
    cases.push((3, tiny, 1e-12));
    cases.push((3, s_curve(1e-8, 0.0, 0.0), 1e-10));
    cases.push((4, translated, 0.5));

    for (id, curve, error) in cases {
        println!("case,{id},{error:.17},{:.17}", curve_length(&curve, error));
    }
}

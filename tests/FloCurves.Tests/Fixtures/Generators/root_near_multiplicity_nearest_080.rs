use flo_curves::bezier::roots::{find_bezier_roots, polynomial_to_bezier, nearest_point_on_curve_bezier_root_finder};
use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

fn emit_root_case(name: &str, epsilon: f64, has_crossing_pair: bool) {
    // f(t) = (t - 0.5)^2 +/- epsilon, converted through the public API.
    let constant = if has_crossing_pair { 0.25 - epsilon } else { 0.25 + epsilon };
    let controls = polynomial_to_bezier::<Coord2, 3>([constant, -1.0, 1.0]);
    let roots = find_bezier_roots(controls);
    println!("root,{name},{epsilon:.17e},{}", roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_triple_root_case() {
    // f(t) = (t - 0.5)^3, an odd-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 4>([-0.125, 0.75, -1.5, 1.0]);
    let roots = find_bezier_roots(controls);
    println!("root,triple_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_fifth_root_case() {
    // f(t) = (t - 0.5)^5, a fifth-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 6>([-0.03125, 0.3125, -1.25, 2.5, -2.5, 1.0]);
    let roots = find_bezier_roots(controls);
    println!("root,fifth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_seventh_root_case() {
    // f(t) = (t - 0.5)^7, a seventh-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 8>([
        -1.0 / 128.0, 7.0 / 64.0, -21.0 / 32.0, 35.0 / 16.0,
        -35.0 / 8.0, 21.0 / 4.0, -7.0 / 2.0, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,seventh_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_nearest_case(name: &str, query_y: f64) {
    // A symmetric arch whose squared-distance stationarity polynomial develops
    // a triple root at the central query y=7/12. Probe only nearby finite inputs.
    let curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(1.0 / 3.0, 1.0), Coord2(2.0 / 3.0, 1.0)),
        Coord2(1.0, 0.0),
    );
    let query = Coord2(0.5, query_y);
    let t = nearest_point_on_curve_bezier_root_finder(&curve, &query);
    let point = curve.point_at_pos(t);
    println!("nearest,{name},{query_y:.17e},{t:.17e};{:.17e};{:.17e}", point.0, point.1);
}

fn main() {
    let case = std::env::args().nth(1).expect("case name required");
    match case.as_str() {
        "pair_1e4" => emit_root_case("pair_1e4", 1.0e-4, true),
        "pair_1e8" => emit_root_case("pair_1e8", 1.0e-8, true),
        "pair_1e12" => emit_root_case("pair_1e12", 1.0e-12, true),
        "no_roots_1e8" => emit_root_case("no_roots_1e8", 1.0e-8, false),
        "tangent_exact" => emit_root_case("tangent_exact", 0.0, true),
        "triple_exact" => emit_exact_triple_root_case(),
        "fifth_exact" => emit_exact_fifth_root_case(),
        "seventh_exact" => emit_exact_seventh_root_case(),
        "nearest_below_1e4" => emit_nearest_case("nearest_below_1e4", 7.0 / 12.0 - 1.0e-4),
        "nearest_above_1e4" => emit_nearest_case("nearest_above_1e4", 7.0 / 12.0 + 1.0e-4),
        "nearest_below_1e6" => emit_nearest_case("nearest_below_1e6", 7.0 / 12.0 - 1.0e-6),
        "nearest_above_1e6" => emit_nearest_case("nearest_above_1e6", 7.0 / 12.0 + 1.0e-6),
        "nearest_exact" => emit_nearest_case("nearest_exact", 7.0 / 12.0),
        _ => panic!("unknown case"),
    }
}

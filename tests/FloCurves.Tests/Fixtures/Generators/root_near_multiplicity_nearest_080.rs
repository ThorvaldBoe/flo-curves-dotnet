use flo_curves::bezier::roots::{find_bezier_roots, polynomial_to_bezier, nearest_point_on_curve_bezier_root_finder};
use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;
use std::convert::TryInto;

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

fn emit_exact_ninth_root_case() {
    // f(t) = (t - 0.5)^9, a ninth-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 10>([
        -1.0 / 512.0, 9.0 / 256.0, -9.0 / 32.0, 21.0 / 16.0,
        -63.0 / 16.0, 63.0 / 8.0, -21.0 / 2.0, 9.0, -9.0 / 2.0, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,ninth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_eleventh_root_case() {
    // f(t) = (t - 0.5)^11, an eleventh-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 12>([
        -1.0 / 2048.0, 11.0 / 1024.0, -55.0 / 512.0, 165.0 / 256.0,
        -165.0 / 64.0, 231.0 / 32.0, -231.0 / 16.0, 165.0 / 8.0,
        -165.0 / 8.0, 55.0 / 4.0, -11.0 / 2.0, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,eleventh_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_thirteenth_root_case() {
    // f(t) = (t - 0.5)^13, a thirteenth-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 14>([
        -0.0001220703125, 0.003173828125, -0.0380859375, 0.279296875,
        -1.396484375, 5.02734375, -13.40625, 26.8125, -40.21875,
        44.6875, -35.75, 19.5, -6.5, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,thirteenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_fifteenth_root_case() {
    // f(t) = (t - 0.5)^15, a fifteenth-multiplicity exact crossing.
    let controls = polynomial_to_bezier::<Coord2, 16>([
        -0.000030517578125, 0.00091552734375, -0.0128173828125,
        0.111083984375, -0.66650390625, 2.9326171875, -9.775390625,
        25.13671875, -50.2734375, 78.203125, -93.84375, 85.3125,
        -56.875, 26.25, -7.5, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,fifteenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_sixteenth_root_case() {
    // f(t) = (t - 0.5)^16, an even-multiplicity tangent root.
    let controls = polynomial_to_bezier::<Coord2, 17>([
        0.0000152587890625, -0.00048828125, 0.00732421875, -0.068359375,
        0.4443359375, -2.1328125, 7.8203125, -22.34375, 50.2734375,
        -89.375, 125.125, -136.5, 113.75, -70.0, 30.0, -8.0, 1.0,
    ]);
    let roots = find_bezier_roots(controls);
    println!("root,sixteenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn binomial(n: usize, k: usize) -> f64 {
    let k = k.min(n - k);
    (1..=k).fold(1u64, |value, index| value * (n + 1 - index) as u64 / index as u64) as f64
}

fn centered_root_polynomial(degree: usize) -> Vec<f64> {
    (0..=degree).map(|power| binomial(degree, power) * (-0.5f64).powi((degree - power) as i32)).collect()
}

fn emit_exact_eighteenth_root_case() {
    let coefficients: [f64; 19] = centered_root_polynomial(18).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 19>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,eighteenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_twentieth_root_case() {
    let coefficients: [f64; 21] = centered_root_polynomial(20).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 21>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,twentieth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_seventeenth_root_case() {
    let coefficients: [f64; 18] = centered_root_polynomial(17).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 18>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,seventeenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_nineteenth_root_case() {
    let coefficients: [f64; 20] = centered_root_polynomial(19).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 20>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,nineteenth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_twentysecond_root_case() {
    let coefficients: [f64; 23] = centered_root_polynomial(22).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 23>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,twentysecond_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn emit_exact_twentyfourth_root_case() {
    let coefficients: [f64; 25] = centered_root_polynomial(24).try_into().unwrap();
    let controls = polynomial_to_bezier::<Coord2, 25>(coefficients);
    let roots = find_bezier_roots(controls);
    println!("root,twentyfourth_exact,0.00000000000000000e0,{}",
        roots.iter().map(|t| format!("{t:.17e}")).collect::<Vec<_>>().join(";"));
}

fn off_center_root_controls<const N: usize>() -> [Coord2; N] {
    let degree = N - 1;
    std::array::from_fn(|k| Coord2(
        k as f64 / degree as f64,
        (-3.0f64 / 8.0).powi((degree - k) as i32) * (5.0f64 / 8.0).powi(k as i32),
    ))
}

fn emit_off_center_root_case<const N: usize>(name: &str) {
    // Bernstein controls for (t - 3/8)^(N-1). The root is off-center, and
    // degree 24 is even while degree 25 is an odd crossing.
    let controls = off_center_root_controls::<N>();
    let roots = find_bezier_roots(controls);
    println!("root,{name},0.00000000000000000e0,{}",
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
        "ninth_exact" => emit_exact_ninth_root_case(),
        "eleventh_exact" => emit_exact_eleventh_root_case(),
        "thirteenth_exact" => emit_exact_thirteenth_root_case(),
        "fifteenth_exact" => emit_exact_fifteenth_root_case(),
        "sixteenth_exact" => emit_exact_sixteenth_root_case(),
        "eighteenth_exact" => emit_exact_eighteenth_root_case(),
        "twentieth_exact" => emit_exact_twentieth_root_case(),
        "seventeenth_exact" => emit_exact_seventeenth_root_case(),
        "nineteenth_exact" => emit_exact_nineteenth_root_case(),
        "twentysecond_exact" => emit_exact_twentysecond_root_case(),
        "twentyfourth_exact" => emit_exact_twentyfourth_root_case(),
        "twentyfourth_off_center" => emit_off_center_root_case::<25>("twentyfourth_off_center"),
        "twentyfifth_off_center" => emit_off_center_root_case::<26>("twentyfifth_off_center"),
        "nearest_below_1e4" => emit_nearest_case("nearest_below_1e4", 7.0 / 12.0 - 1.0e-4),
        "nearest_above_1e4" => emit_nearest_case("nearest_above_1e4", 7.0 / 12.0 + 1.0e-4),
        "nearest_below_1e6" => emit_nearest_case("nearest_below_1e6", 7.0 / 12.0 - 1.0e-6),
        "nearest_above_1e6" => emit_nearest_case("nearest_above_1e6", 7.0 / 12.0 + 1.0e-6),
        "nearest_exact" => emit_nearest_case("nearest_exact", 7.0 / 12.0),
        _ => panic!("unknown case"),
    }
}

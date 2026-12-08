use flo_curves::bezier::roots::{find_bezier_roots, polynomial_to_bezier};
use flo_curves::geo::Coord2;

fn evaluate<const N: usize>(coefficients: [f64; N]) -> Vec<f64> {
    find_bezier_roots(polynomial_to_bezier::<Coord2, N>(coefficients)).into_iter().collect()
}

fn solve(coefficients: &[f64]) -> Vec<f64> {
    match coefficients {
        [a, b] => evaluate([*a, *b]),
        [a, b, c] => evaluate([*a, *b, *c]),
        [a, b, c, d] => evaluate([*a, *b, *c, *d]),
        [a, b, c, d, e] => evaluate([*a, *b, *c, *d, *e]),
        [a, b, c, d, e, f] => evaluate([*a, *b, *c, *d, *e, *f]),
        [a, b, c, d, e, f, g] => evaluate([*a, *b, *c, *d, *e, *f, *g]),
        [a, b, c, d, e, f, g, h] => evaluate([*a, *b, *c, *d, *e, *f, *g, *h]),
        [a, b, c, d, e, f, g, h, i] => evaluate([*a, *b, *c, *d, *e, *f, *g, *h, *i]),
        _ => panic!("unsupported polynomial degree"),
    }
}

fn polynomial(roots: &[f64]) -> Vec<f64> {
    let mut coefficients = vec![1.0];
    for root in roots {
        let mut next = vec![0.0; coefficients.len() + 1];
        for (index, coefficient) in coefficients.iter().enumerate() {
            next[index] += -root * coefficient;
            next[index + 1] += coefficient;
        }
        coefficients = next;
    }
    coefficients
}

fn main() {
    let cases: [(&str, &[f64], f64); 18] = [
        ("degree1", &[0.1], 1.0),
        ("degree2", &[0.15, 0.85], 1.0),
        ("degree3", &[0.1, 0.4, 0.9], 1.0),
        ("degree4", &[0.05, 0.25, 0.6, 0.95], 1.0),
        ("degree5", &[0.03, 0.22, 0.48, 0.73, 0.96], 1.0),
        ("degree6", &[0.08, 0.2, 0.4, 0.6, 0.8, 0.92], 1.0),
        ("degree7", &[0.07, 0.18, 0.31, 0.5, 0.68, 0.83, 0.95], 1.0),
        ("degree8", &[0.04, 0.16, 0.28, 0.41, 0.59, 0.71, 0.84, 0.96], 1.0),
        ("mixed_range", &[-0.5, 0.25, 1.5], 1.0),
        ("outside_range", &[-2.0, -1.5], 1.0),
        ("near_start", &[0.0001, 0.4, 0.8], 1.0),
        ("near_end", &[0.2, 0.6, 0.9999], 1.0),
        ("clustered", &[0.3, 0.3001, 0.8], 1.0),
        ("triple_odd", &[0.25, 0.25, 0.25, 0.75], 1.0),
        ("double_even", &[0.2, 0.2, 0.7], 1.0),
        ("scaled_small", &[0.15, 0.42, 0.82], 1e-12),
        ("scaled_large", &[0.15, 0.42, 0.82], 1e12),
        ("clustered_tiny_scale", &[0.3, 0.3001, 0.8], 1e-6),
    ];
    println!("case,coefficients,rust_roots");
    for (name, known_roots, scale) in cases {
        let coefficients = polynomial(known_roots).into_iter().map(|value| value * scale).collect::<Vec<_>>();
        let roots = solve(&coefficients);
        let coeffs = coefficients.iter().map(|x| format!("{x:.17e}")).collect::<Vec<_>>().join(";");
        let roots = roots.iter().map(|x| format!("{x:.17e}")).collect::<Vec<_>>().join(";");
        println!("{name},{coeffs},{roots}");
    }
}

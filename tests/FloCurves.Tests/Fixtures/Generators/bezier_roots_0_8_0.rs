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
    let cases: [(&str, &[f64]); 10] = [
        ("degree1", &[0.1]),
        ("degree2", &[0.15, 0.85]),
        ("degree3", &[0.1, 0.4, 0.9]),
        ("degree4", &[0.05, 0.25, 0.6, 0.95]),
        ("degree5", &[0.03, 0.22, 0.48, 0.73, 0.96]),
        ("degree6", &[0.08, 0.2, 0.4, 0.6, 0.8, 0.92]),
        ("degree7", &[0.07, 0.18, 0.31, 0.5, 0.68, 0.83, 0.95]),
        ("degree8", &[0.04, 0.16, 0.28, 0.41, 0.59, 0.71, 0.84, 0.96]),
        ("mixed_range", &[-0.5, 0.25, 1.5]),
        ("outside_range", &[-2.0, -1.5]),
    ];
    println!("case,coefficients,rust_roots");
    for (name, known_roots) in cases {
        let coefficients = polynomial(known_roots);
        let roots = solve(&coefficients);
        let coeffs = coefficients.iter().map(|x| format!("{x:.17e}")).collect::<Vec<_>>().join(";");
        let roots = roots.iter().map(|x| format!("{x:.17e}")).collect::<Vec<_>>().join(";");
        println!("{name},{coeffs},{roots}");
    }
}

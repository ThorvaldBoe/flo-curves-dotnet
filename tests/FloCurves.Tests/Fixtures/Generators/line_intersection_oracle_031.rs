// Translates the line intersection tests from flo_curves 0.3.1 tag
// fccd933942532562557be2a61a706ebc0a1f1888 (roots 0.0.6).
use flo_curves::*;
use flo_curves::line::*;

fn emit(name: &str, value: Option<Coord2>) {
    match value {
        Some(point) => println!("{name},hit,{:.17},{:.17}", point.0, point.1),
        None => println!("{name},none,,"),
    }
}

fn main() {
    let horizontal = (Coord2(0.0, 0.0), Coord2(1.0, 0.0));
    let parallel_disjoint = (Coord2(0.0, 1.0), Coord2(1.0, 1.0));
    emit("parallel-disjoint", line_intersects_line(&horizontal, &parallel_disjoint));

    for (name, delta) in [
        ("below", f64::from_bits(2e-12f64.to_bits() - 1)),
        ("equal", 2e-12),
        ("above", f64::from_bits(2e-12f64.to_bits() + 1)),
    ] {
        let shallow = (Coord2(0.0, delta / 2.0), Coord2(1.0, -delta / 2.0));
        emit(&format!("line-line-divisor-{name}"), line_intersects_line(&horizontal, &shallow));
    }
}

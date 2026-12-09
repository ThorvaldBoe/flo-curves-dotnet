use flo_curves::bezier::*;
use flo_curves::Coord2;

fn emit(name: &str, scale: f64, tx: f64, ty: f64) {
    let curve = Curve::from_points(
        Coord2(tx, ty),
        (Coord2(tx + scale, ty), Coord2(tx + scale, ty)),
        Coord2(tx, ty),
    );
    let output = offset(&curve, 3.0 * scale, 17.0 * scale);
    println!("case,{name},{}", output.len());
    for (index, curve) in output.iter().enumerate() {
        let p0 = curve.start_point();
        let (p1, p2) = curve.control_points();
        let p3 = curve.end_point();
        println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1);
    }
}

fn main() {
    // The same repeated-control cusp as cusp_offset_oracle_031.rs, scaled/translated with offsets scaled too.
    emit("tiny_repeated_cusp", 1.0e-6, 0.0, 0.0);
    emit("large_repeated_cusp", 1.0e6, 0.0, 0.0);
    emit("translated_repeated_cusp", 10.0, 1.0e9, -1.0e9);
    emit("translated_large_repeated_cusp", 1.0e6, 1.0e12, -1.0e12);
}

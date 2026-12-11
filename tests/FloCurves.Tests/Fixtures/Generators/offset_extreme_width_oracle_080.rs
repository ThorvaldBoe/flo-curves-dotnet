use flo_curves::bezier::*;
use flo_curves::Coord2;

fn emit(id: &str, method: &str, output: Vec<Curve<Coord2>>) {
    if output.is_empty() { println!("{id},{method},empty"); }
    for (index, curve) in output.iter().enumerate() {
        let (start, (control1, control2), end) = curve.all_points();
        println!("{id},{method},{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}

fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0),
        (Coord2(0.0, 0.0), Coord2(1.0, 0.0)), Coord2(1.0, 0.0));
    for (id, width) in [("positive", 1.7e308), ("negative", -1.7e308)] {
        emit(id, "offset", offset(&curve, width, width));
        emit(id, "scaling", offset_scaling(&curve, width, width));
        emit(id, "sampling", offset_lms_sampling(&curve, |_| width, |_| 0.0, 16, 0.01)
            .unwrap_or_default());
    }
}

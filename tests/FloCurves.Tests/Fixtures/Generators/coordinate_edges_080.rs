use flo_curves::geo::{Coord2, Coord3, Coordinate};

fn bits(value: f64) -> String {
    format!("{:016X}", value.to_bits())
}

fn encode(value: f64) -> String {
    if value.is_nan() { "nan".to_string() }
    else if value == f64::INFINITY { "+inf".to_string() }
    else if value == f64::NEG_INFINITY { "-inf".to_string() }
    else { bits(value) }
}

fn emit_selection<T: Coordinate>(dimensions: &str, id: &str, first: T, second: T) {
    let biggest = T::from_biggest_components(first, second);
    let smallest = T::from_smallest_components(first, second);
    for (operation, point) in [("big", biggest), ("small", smallest)] {
        for component in 0..T::len() {
            println!("select,{dimensions},{id},{operation},{component},{}", bits(point.get(component)));
        }
    }
}

fn emit_round<T: Coordinate>(dimensions: &str, cases: &[(&str, T, f64)]) {
    for (id, point, accuracy) in cases {
        let rounded = point.round(*accuracy);
        let values = (0..T::len()).map(|component| encode(rounded.get(component))).collect::<Vec<_>>();
        println!("round,{dimensions},{id},{}", values.join(","));
    }
}

fn emit_near<T: Coordinate>(dimensions: &str, cases: &[(&str, T, T, f64)]) {
    for (id, point, other, max_distance) in cases {
        println!("near,{dimensions},{id},{}", point.is_near_to(other, *max_distance));
    }
}

fn emit_smooth<T: Coordinate>(id: &str, points: &[T], weights: &[f64]) {
    for (index, point) in T::smooth(points, weights).iter().enumerate() {
        let values = (0..T::len()).map(|component| encode(point.get(component))).collect::<Vec<_>>();
        println!("smooth,coord3,{id},{index},{}", values.join(","));
    }
}

fn main() {
    let nan1 = f64::from_bits(0x7ff8_0000_0000_0001);
    let nan2 = f64::from_bits(0x7ff8_0000_0000_0002);
    let zero = 0.0;
    let neg_zero = -0.0;

    for (id, first, second) in [
        ("signed_zero_forward", Coord2(neg_zero, 4.0), Coord2(zero, 4.0)),
        ("signed_zero_reverse", Coord2(zero, 4.0), Coord2(neg_zero, 4.0)),
        ("nan_first", Coord2(nan1, nan1), Coord2(3.0, 4.0)),
        ("nan_second", Coord2(3.0, 4.0), Coord2(nan2, nan2)),
        ("nan_payload_tie", Coord2(nan1, nan1), Coord2(nan2, nan2)),
    ] {
        emit_selection("coord2", id, first, second);
    }

    for (id, first, second) in [
        ("signed_zero_forward", Coord3(neg_zero, 4.0, 7.0), Coord3(zero, 4.0, 8.0)),
        ("signed_zero_reverse", Coord3(zero, 4.0, 8.0), Coord3(neg_zero, 4.0, 7.0)),
        ("nan_first", Coord3(nan1, nan1, nan1), Coord3(3.0, 4.0, 5.0)),
        ("nan_second", Coord3(3.0, 4.0, 5.0), Coord3(nan2, nan2, nan2)),
        ("nan_payload_tie", Coord3(nan1, nan1, nan1), Coord3(nan2, nan2, nan2)),
    ] {
        emit_selection("coord3", id, first, second);
    }

    emit_round("coord3", &[
        ("half_ties", Coord3(0.5, -0.5, 1.5), 1.0),
        ("negative_accuracy", Coord3(1.2, -1.2, 0.1), -0.5),
        ("signed_zero", Coord3(neg_zero, zero, neg_zero), 1.0),
        ("zero_accuracy", Coord3(1.25, -2.75, 0.0), 0.0),
        ("nan_accuracy", Coord3(1.25, -2.75, 3.5), f64::NAN),
        ("infinite_accuracy", Coord3(1.25, -2.75, 3.5), f64::INFINITY),
        ("nonfinite_values", Coord3(f64::INFINITY, f64::NEG_INFINITY, nan1), 1.0),
    ]);

    emit_near("coord3", &[
        ("boundary", Coord3(0.0, 0.0, 0.0), Coord3(3.0, 4.0, 0.0), 5.0),
        ("below_boundary", Coord3(0.0, 0.0, 0.0), Coord3(3.0, 4.0, 0.0), f64::from_bits(5.0f64.to_bits() - 1)),
        ("negative_threshold", Coord3(0.0, 0.0, 0.0), Coord3(3.0, 4.0, 0.0), -5.0),
        ("infinite_delta_finite_threshold", Coord3(f64::INFINITY, 0.0, 0.0), Coord3::origin(), 5.0),
        ("infinite_delta_infinite_threshold", Coord3(f64::INFINITY, 0.0, 0.0), Coord3::origin(), f64::INFINITY),
        ("same_infinity", Coord3(f64::INFINITY, 0.0, 0.0), Coord3(f64::INFINITY, 0.0, 0.0), f64::INFINITY),
        ("nan_delta", Coord3(nan1, 0.0, 0.0), Coord3::origin(), f64::INFINITY),
        ("infinite_threshold", Coord3(1.0, 2.0, 3.0), Coord3(3.0, 4.0, 5.0), f64::INFINITY),
        ("nan_threshold", Coord3(1.0, 2.0, 3.0), Coord3(3.0, 4.0, 5.0), f64::NAN),
    ]);

    let points = [Coord3(1.0, 10.0, 100.0), Coord3(2.0, 20.0, 200.0), Coord3(3.0, 30.0, 300.0)];
    for (id, weights) in [
        ("empty", &[][..]),
        ("single", &[1.0][..]),
        ("even_two", &[0.25, 0.75][..]),
        ("even_four", &[0.1, 0.2, 0.3, 0.4][..]),
        ("wide_seven", &[0.05, 0.1, 0.15, 0.2, 0.2, 0.15, 0.15][..]),
        ("nan_weight", &[0.0, f64::NAN, 0.0][..]),
    ] {
        emit_smooth(id, &points, weights);
    }
}

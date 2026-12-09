use flo_curves::Coord2;
use flo_curves::Coordinate;

fn encode(value: f64) -> String {
    if value.is_nan() { "nan".to_string() }
    else if value == f64::INFINITY { "+inf".to_string() }
    else if value == f64::NEG_INFINITY { "-inf".to_string() }
    else { format!("{:016X}", value.to_bits()) }
}

fn main() {
    let nan = f64::NAN;
    let inf = f64::INFINITY;
    let ninf = f64::NEG_INFINITY;
    let nan_cases = [
        ("x_nan", Coord2(nan, 0.0)),
        ("y_nan", Coord2(0.0, nan)),
        ("positive_infinity", Coord2(inf, 0.0)),
        ("negative_infinity", Coord2(0.0, ninf)),
        ("nan_and_infinity", Coord2(nan, inf)),
    ];
    for (id, point) in nan_cases { println!("nan,{id},{}", point.is_nan()); }

    let round_cases = [
        ("half_ties", Coord2(0.5, -0.5), 1.0),
        ("negative_accuracy", Coord2(1.2, -1.2), -0.5),
        ("signed_zero", Coord2(-0.0, 0.0), 1.0),
        ("zero_accuracy", Coord2(1.25, -2.75), 0.0),
        ("nan_accuracy", Coord2(1.25, -2.75), nan),
        ("infinite_accuracy", Coord2(1.25, -2.75), inf),
        ("infinite_values", Coord2(inf, ninf), 1.0),
        ("nan_component", Coord2(nan, inf), 1.0),
    ];
    for (id, point, accuracy) in round_cases {
        let rounded = point.round(accuracy);
        println!("round,{id},{},{}", encode(rounded.0), encode(rounded.1));
    }

    let near_cases = [
        ("boundary", Coord2(0.0, 0.0), Coord2(3.0, 4.0), 5.0),
        ("below_boundary", Coord2(0.0, 0.0), Coord2(3.0, 4.0), f64::from_bits(0x4013_FFFF_FFFF_FFFF)),
        ("negative_threshold", Coord2(0.0, 0.0), Coord2(3.0, 4.0), -5.0),
        ("infinite_delta_finite_threshold", Coord2(inf, 0.0), Coord2(0.0, 0.0), 5.0),
        ("infinite_delta_infinite_threshold", Coord2(inf, 0.0), Coord2(0.0, 0.0), inf),
        ("same_infinity", Coord2(inf, 0.0), Coord2(inf, 0.0), inf),
        ("nan_delta", Coord2(nan, 0.0), Coord2(0.0, 0.0), inf),
        ("finite_infinite_threshold", Coord2(1.0, 2.0), Coord2(3.0, 4.0), inf),
        ("nan_threshold", Coord2(1.0, 2.0), Coord2(3.0, 4.0), nan),
    ];
    for (id, point, other, max_distance) in near_cases {
        println!("near,{id},{}", point.is_near_to(&other, max_distance));
    }

    let points = [Coord2(1.0, 10.0), Coord2(2.0, 20.0), Coord2(3.0, 30.0)];
    let smooth_cases: [(&str, &[f64]); 6] = [
        ("empty", &[]),
        ("single", &[1.0]),
        ("even_two", &[0.5, 0.5]),
        ("even_four", &[0.1, 0.2, 0.3, 0.4]),
        ("wide_seven", &[0.05, 0.1, 0.15, 0.2, 0.2, 0.15, 0.15]),
        ("nan_weight", &[0.0, nan, 0.0]),
    ];
    for (id, weights) in smooth_cases {
        for (index, point) in Coord2::smooth(&points, weights).iter().enumerate() {
            println!("smooth,{id},{index},{},{}", encode(point.0), encode(point.1));
        }
    }

    let point = Coord2(1.0, 2.0);
    for index in [2usize, 3usize, usize::MAX] {
        let panics = std::panic::catch_unwind(|| point.get(index)).is_err();
        println!("invalid_index,{index},{panics}");
    }
}

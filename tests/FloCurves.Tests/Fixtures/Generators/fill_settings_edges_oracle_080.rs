use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::Curve;
use flo_curves::geo::{Coord2, Coordinate};

fn circle_cast(center: Coord2, radius: f64) -> impl Fn(Coord2, Coord2) -> Vec<RayCollision<Coord2, i32>> {
    move |from, to| {
        let direction = (to - from).to_unit_vector();
        vec![RayCollision::new(center + direction * radius, 0)]
    }
}

fn main() {
    let center = Coord2(0.0, 0.0);
    let no_hits = |_, _| Vec::<RayCollision<Coord2, i32>>::new();

    let step_cases = [
        ("negative", -0.75),
        ("near_below", f64::from_bits(0x3FE6_A09E_667F_3BCC)),
        ("near_equal", 0.7071067811865476),
        ("near_above", f64::from_bits(0x3FE6_A09E_667F_3BCE)),
        ("positive_infinity", f64::INFINITY),
        ("negative_infinity", f64::NEG_INFINITY),
    ];
    for (name, step) in step_cases {
        let settings = FillSettings::default().with_step(step);
        let outline = trace_outline_convex(center, &settings, circle_cast(center, 1.0));
        println!("step,{name},{},{}", encode(step), outline.len());
    }
    for (name, step) in [("zero_no_hits", 0.0), ("nan_no_hits", f64::NAN)] {
        let settings = FillSettings::default().with_step(step);
        let outline = trace_outline_convex(center, &settings, no_hits);
        println!("step,{name},{},{}", encode(step), outline.len());
    }

    let fit_cases = [
        ("zero", 0.0),
        ("negative", -0.25),
        ("below_default", f64::from_bits(0x3FDF_FFFF_FFFF_FFFF)),
        ("default", 0.5),
        ("above_default", f64::from_bits(0x3FE0_0000_0000_0001)),
        ("nan", f64::NAN),
        ("positive_infinity", f64::INFINITY),
        ("negative_infinity", f64::NEG_INFINITY),
    ];
    for (name, fit_error) in fit_cases {
        let settings = FillSettings::default().with_step(100.0).with_fit_error(fit_error);
        let path = flood_fill_convex::<SimpleBezierPath, Coord2, i32, _, _>(
            center, &settings, circle_cast(center, 10.0));
        match path {
            Some(path) => println!("fit,{name},{},{}", encode(fit_error), path.to_curves::<Curve<Coord2>>().len()),
            None => println!("fit,{name},{},none", encode(fit_error)),
        }
    }
}

fn encode(value: f64) -> String {
    if value.is_nan() { "nan".to_string() }
    else if value == f64::INFINITY { "+inf".to_string() }
    else if value == f64::NEG_INFINITY { "-inf".to_string() }
    else { format!("{:016X}", value.to_bits()) }
}

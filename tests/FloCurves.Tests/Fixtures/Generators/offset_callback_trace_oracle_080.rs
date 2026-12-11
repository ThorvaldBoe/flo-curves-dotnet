use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::cell::RefCell;

fn dump(name: &str, trace: &RefCell<Vec<(char, u64)>>) {
    for (kind, bits) in trace.borrow().iter() {
        println!("{name},{kind},{bits:016x}");
    }
}

fn main() {
    println!("method,kind,parameter_bits");
    let curve = Curve::from_points(Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, -10.0)), Coord2(10.0, 0.0));
    let sampling_trace = RefCell::new(Vec::new());
    let normal = |t: f64| { sampling_trace.borrow_mut().push(('n', t.to_bits())); 0.5 + 6.0*t*(1.0-t) };
    let tangent = |t: f64| { sampling_trace.borrow_mut().push(('t', t.to_bits())); 3.0*(2.0*std::f64::consts::PI*t).sin() + 1.5*(6.0*std::f64::consts::PI*t).sin() };
    let _ = offset_lms_sampling(&curve, normal, tangent, 48, 0.1);
    dump("sampling", &sampling_trace);

    let subdivision_trace = RefCell::new(Vec::new());
    let normal = |t: f64| { subdivision_trace.borrow_mut().push(('n', t.to_bits())); 0.5 + 6.0*t*(1.0-t) };
    let tangent = |t: f64| { subdivision_trace.borrow_mut().push(('t', t.to_bits())); 3.0*(2.0*std::f64::consts::PI*t).sin() + 1.5*(6.0*std::f64::consts::PI*t).sin() };
    let options = SubdivisionOffsetOptions::default().with_max_distance(10.0).with_max_error(0.25);
    let _ = offset_lms_subdivisions(&curve, normal, tangent, &options);
    dump("subdivisions", &subdivision_trace);
}
use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::f64;
fn c(p: [(f64,f64);4]) -> Curve<Coord2> { Curve::from_points(Coord2(p[0].0,p[0].1),(Coord2(p[1].0,p[1].1),Coord2(p[2].0,p[2].1)),Coord2(p[3].0,p[3].1)) }
fn fmt(v: f64) -> String { if v.is_nan() { "NaN".into() } else if v == f64::INFINITY { "Infinity".into() } else if v == f64::NEG_INFINITY { "-Infinity".into() } else { format!("{:.17}", v) } }
fn emit(name: &str, curve: Curve<Coord2>, a: f64, b: f64) {
 let output = offset(&curve, a, b);
 if output.is_empty() { println!("{name},0"); }
 for (i, q) in output.iter().enumerate() {
   let p0=q.start_point(); let (p1,p2)=q.control_points(); let p3=q.end_point();
   let coords=[p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1];
   print!("{name},{i}"); for v in coords { print!(",{}",fmt(v)); } println!();
 }
}
fn main() {
 let line = c([(0.,0.),(3.,0.),(7.,0.),(10.,0.)]);
 emit("line_zero", line, 0., 0.);
 emit("line_negative", line, -3., -17.);
 emit("line_nan_initial", line, f64::NAN, 17.);
 emit("line_nan_final", line, 3., f64::NAN);
 emit("line_pos_inf_initial", line, f64::INFINITY, 17.);
 emit("line_pos_inf_final", line, 3., f64::INFINITY);
 emit("line_neg_inf_initial", line, f64::NEG_INFINITY, 17.);
 emit("line_neg_inf_final", line, 3., f64::NEG_INFINITY);
 let point = c([(1.,2.),(1.,2.),(1.,2.),(1.,2.)]);
 emit("point_zero", point, 0., 0.);
}

use flo_curves::bezier::*;
use flo_curves::Coord2;
fn c(p: [(f64,f64);4]) -> Curve<Coord2> { Curve::from_points(Coord2(p[0].0,p[0].1),(Coord2(p[1].0,p[1].1),Coord2(p[2].0,p[2].1)),Coord2(p[3].0,p[3].1)) }
fn main() {
 let inputs: [[(f64,f64);4];4] = [
  [(0.,0.),(3.,0.),(7.,0.),(10.,0.)],
  [(110.,110.),(110.,300.),(500.,300.),(500.,110.)],
  [(0.,0.),(0.,100.),(100.,-100.),(100.,0.)],
  [(534.170654296875,832.8574829101563),(534.3781127929688,832.078369140625),(534.73828125,832.8485107421875),(534.170654296875,832.8574829101563)],
 ];
 for (id, p) in inputs.iter().enumerate() {
  let output = offset(&c(*p),3.,17.);
  if output.is_empty() { println!("{id},0"); }
  for (i, curve) in output.iter().enumerate() {
   let p0=curve.start_point(); let (p1,p2)=curve.control_points(); let p3=curve.end_point();
   println!("{id},{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
  }
 }
}

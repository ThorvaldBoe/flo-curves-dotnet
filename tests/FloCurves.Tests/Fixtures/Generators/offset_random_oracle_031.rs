use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::env;
use std::fs;
fn main() {
 let input=env::args().nth(1).expect("input CSV");
 for line in fs::read_to_string(input).unwrap().lines() {
  let f: Vec<f64> = line.split(',').map(|v|v.parse().unwrap()).collect();
  let id=f[0] as usize;
  let c=Curve::from_points(Coord2(f[1],f[2]),(Coord2(f[3],f[4]),Coord2(f[5],f[6])),Coord2(f[7],f[8]));
  let out=offset(&c,f[9],f[10]);
  if out.is_empty(){println!("{id},empty");}
  for (i,curve) in out.iter().enumerate(){
   let p0=curve.start_point();let (p1,p2)=curve.control_points();let p3=curve.end_point();
   println!("{id},{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
  }
 }
}
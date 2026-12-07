use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::env;
use std::fs;
fn emit(id: usize, method: &str, output: Vec<Curve<Coord2>>) {
 if output.is_empty(){println!("{id},{method},empty");}
 for (i,c) in output.iter().enumerate(){
  let (p0,(p1,p2),p3)=c.all_points();
  println!("{id},{method},{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
 }
}
fn main(){
 let input=env::args().nth(1).expect("input CSV");
 for line in fs::read_to_string(input).unwrap().lines(){
  let f:Vec<f64>=line.split(',').map(|v|v.parse().unwrap()).collect();let id=f[0] as usize;
  let c=Curve::from_points(Coord2(f[1],f[2]),(Coord2(f[3],f[4]),Coord2(f[5],f[6])),Coord2(f[7],f[8]));
  emit(id,"offset",offset(&c,f[9],f[10]));
  emit(id,"scaling",offset_scaling(&c,f[9],f[10]));
  emit(id,"sampling",offset_lms_sampling(&c,|t| (f[10]-f[9])*t+f[9], |_| 0.0, 16, 0.01).unwrap_or_default());
  emit(id,"subdivisions",offset_lms_subdivisions(&c,|t| (f[10]-f[9])*t+f[9], |_| 0.0, &SubdivisionOffsetOptions::default()).unwrap_or_default());
 }
}
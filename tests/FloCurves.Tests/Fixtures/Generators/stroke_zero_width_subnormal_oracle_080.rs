use flo_curves::bezier::path::*;
use flo_curves::Coord2;
fn number(value:f64)->String { if value.is_nan(){"NaN".to_string()} else {format!("{value:.17e}")} }
fn main(){
 println!("kind,scale,path,segment,a,b,c,d,e,f,g,h");
 for (case_index,scale) in [1e-163_f64,1e-164_f64,1e-165_f64].iter().enumerate(){
  let scale=*scale;
  let arch=(Coord2(0.0,0.0),vec![(Coord2(0.0,10.0*scale),Coord2(10.0*scale,10.0*scale),Coord2(10.0*scale,0.0))]);
  let output=stroke_path::<SimpleBezierPath,Coord2>(&arch,0.0,&StrokeOptions::default());
  println!("case,{},{},{},,,,,,,,",case_index,number(scale),output.len());
  for (pi,path) in output.iter().enumerate(){ println!("path,{},{},{},{}",case_index,pi,number(path.0.0),number(path.0.1)); let mut start=path.0; for (si,seg) in path.1.iter().enumerate(){println!("segment,{},{},{},{},{},{},{},{},{},{},{},{}",case_index,number(scale),pi,si,number(start.0),number(start.1),number(seg.0.0),number(seg.0.1),number(seg.1.0),number(seg.1.1),number(seg.2.0),number(seg.2.1));start=seg.2;}}
 }
}

use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;
fn main(){
 let outer=Circle::new(Coord2(2.0,2.0),2.0).to_path::<SimpleBezierPath>();
 let inner=Circle::new(Coord2(2.0,2.0),1.5).to_path::<SimpleBezierPath>();
 let bar=BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.2,1.9)).line_to(Coord2(0.2,2.1)).line_to(Coord2(3.8,2.1)).line_to(Coord2(3.8,1.9)).line_to(Coord2(0.2,1.9)).build();
 let removed=path_remove_overlapped_points::<_,SimpleBezierPath>(&vec![outer,inner,bar],0.01);
 println!("count,{}",removed.len());
 for (pi,(path_start,segments)) in removed.iter().enumerate(){
  println!("path,{pi},{:.17},{:.17},{}",path_start.0,path_start.1,segments.len());
  let mut start=*path_start;
  for (si,(c1,c2,end)) in segments.iter().enumerate(){
   println!("segment,{pi},{si},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",start.0,start.1,c1.0,c1.1,c2.0,c2.1,end.0,end.1);
   start=*end;
  }
 }
}
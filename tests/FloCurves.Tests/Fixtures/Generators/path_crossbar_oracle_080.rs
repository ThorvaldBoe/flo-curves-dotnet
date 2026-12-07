use flo_curves::*;
use flo_curves::arc::*;
use flo_curves::bezier::path::*;
fn main(){
 let outer=Circle::new(Coord2(2.0,2.0),2.0).to_path::<SimpleBezierPath>();
 let inner=Circle::new(Coord2(2.0,2.0),1.7).to_path::<SimpleBezierPath>();
 let bar=BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.2,0.9)).line_to(Coord2(0.2,1.1)).line_to(Coord2(4.0,1.1)).line_to(Coord2(4.0,0.9)).line_to(Coord2(0.2,0.9)).build();
 let removed=path_remove_interior_points::<_,SimpleBezierPath>(&vec![outer,inner,bar],0.01);
 let (path_start, segments)=removed.first().expect("one output path"); let mut start=*path_start;
 println!("count,{}",segments.len());
 for (i,(c1,c2,end)) in segments.iter().enumerate(){
  println!("{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",start.0,start.1,c1.0,c1.1,c2.0,c2.1,end.0,end.1);
  start=*end;
 }
}
use flo_curves::bezier::path::*;
use flo_curves::bezier::Curve;
use flo_curves::*;
fn emit_case(name:&str,path:&SimpleBezierPath){
 for (idx,c) in path.to_curves::<Curve<Coord2>>().iter().enumerate(){let (a,b)=c.control_points();let s=c.start_point();let e=c.end_point();println!("curve,{name}_original,{idx},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",s.0,s.1,a.0,a.1,b.0,b.1,e.0,e.1);}
 for (idx,c) in path.reversed::<SimpleBezierPath>().to_curves::<Curve<Coord2>>().iter().enumerate(){let (a,b)=c.control_points();let s=c.start_point();let e=c.end_point();println!("curve,{name}_reversed,{idx},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",s.0,s.1,a.0,a.1,b.0,b.1,e.0,e.1);}
 let exact: Bounds<Coord2>=path_bounding_box(path);let fast: Bounds<Coord2>=path_fast_bounding_box(path);for(label,b)in[("exact",exact),("fast",fast)]{println!("bounds,{name},{label},{:.17e},{:.17e},{:.17e},{:.17e}",b.min().0,b.min().1,b.max().0,b.max().1);}println!("winding,{name},{}",path.is_clockwise());
}
fn make(scale:f64)->SimpleBezierPath{let o=Coord2(0.0,0.0);BezierPathBuilder::<SimpleBezierPath>::start(o).line_to(o).line_to(Coord2(scale,0.0)).curve_to((Coord2(scale,scale),Coord2(3.0*scale,2.0*scale)),Coord2(4.0*scale,scale)).line_to(Coord2(4.0*scale,0.0)).line_to(o).build()}
fn main(){let e=f64::from_bits(1);let n=f64::MIN_POSITIVE;println!("kind,name,index,a,b,c,d,e,f,g,h");emit_case("min_subnormal",&make(e));emit_case("sixteen_subnormal_steps",&make(16.0*e));emit_case("min_normal",&make(n));}

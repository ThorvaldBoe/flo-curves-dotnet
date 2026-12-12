use flo_curves::{Coord2, Coordinate2D};
use flo_curves::bezier::{fit_curve, BezierCurve, Curve};
fn emit(name:&str, points:&[Coord2]) {
    let curves=fit_curve::<Curve<Coord2>>(points,0.0).expect("fit result");
    for (i,c) in curves.iter().enumerate() { let (a,b)=c.control_points(); let s=c.start_point(); let e=c.end_point(); println!("{name},{i},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",s.x(),s.y(),a.x(),a.y(),b.x(),b.y(),e.x(),e.y()); }
}
fn main() {
    let eps=f64::from_bits(1);
    let cases=[("min_subnormal",eps),("sixteen_subnormal_steps",16.0*eps),("min_normal",f64::MIN_POSITIVE)];
    let xy=[(0.0,0.0),(1.0,1.0),(2.0,2.0),(3.0,2.0),(4.0,1.0),(5.0,0.0),(6.0,-1.0),(7.0,-1.0),(8.0,0.0)];
    println!("case,curve,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for (name,scale) in cases { let points=xy.iter().map(|(x,y)|Coord2(x*scale,y*scale)).collect::<Vec<_>>(); emit(&format!("{name}_forward"),&points); let mut reversed=points.clone(); reversed.reverse(); emit(&format!("{name}_reversed"),&reversed); }
}
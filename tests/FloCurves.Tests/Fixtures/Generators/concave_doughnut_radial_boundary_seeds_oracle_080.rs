use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;
use flo_curves::bezier::Curve;
use flo_curves::geo::Coord2;
use flo_curves::BezierCurve;

fn circle(center: Coord2, radius: f64, from: Coord2, to: Coord2) -> Vec<RayCollision<Coord2, usize>> {
    let from = from - center; let to = to - center;
    let dx = to.0 - from.0; let dy = to.1 - from.1;
    let dr = (dx*dx + dy*dy).sqrt(); let d = from.0*to.1 - to.0*from.1;
    let root = (radius*radius*dr*dr - d*d).sqrt();
    let xc1 = (d*dy + dy.signum()*dx*root)/(dr*dr);
    let xc2 = (d*dy - dy.signum()*dx*root)/(dr*dr);
    let yc1 = (-d*dx + dy.abs()*root)/(dr*dr);
    let yc2 = (-d*dx - dy.abs()*root)/(dr*dr);
    vec![RayCollision::new(Coord2(xc1,yc1)+center,0),RayCollision::new(Coord2(xc2,yc2)+center,0)]
}
fn main() {
 let center=Coord2(10.0,10.0);
 let cases=[("hole_near_inner",49.999),("inner_boundary",50.0),("annulus_near_inner",50.001),("annulus_near_outer",99.999),("outer_boundary",100.0),("outside_near_outer",100.001)];
 for (name,r) in cases {
  let seed=center+Coord2(r,0.0);
  let paths=flood_fill_concave::<SimpleBezierPath,Coord2,usize,_,_>(seed,&FillSettings::default(),|from,to|circle(center,100.0,from,to).into_iter().chain(circle(center,50.0,from,to)).collect::<Vec<_>>());
  match paths { None=>println!("case,{name},{:.17},{:.17},none",seed.0,seed.1),Some(paths)=>{
   println!("case,{name},{:.17},{:.17},{}",seed.0,seed.1,paths.len());
   for (pi,path) in paths.iter().enumerate(){let curves=path.to_curves::<Curve<Coord2>>();println!("path,{name},{pi},{}",curves.len());for(ci,c)in curves.iter().enumerate(){let(a,b)=c.control_points();let s=c.start_point();let e=c.end_point();println!("curve,{name},{pi},{ci},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",s.0,s.1,a.0,a.1,b.0,b.1,e.0,e.1);}}
   let contour=PathContour::from_path(paths,ContourSize(211,211));for &(x,y) in &[(10,10),(60,10),(70,10),(110,10),(210,10)]{println!("topology,{name},{x},{y},{}",contour_point_is_inside(&contour,ContourPosition(x,y)));}
  }}
 }
}

use flo_curves::bezier::{features_for_curve, offset, BezierCurve, BezierCurveFactory, Curve, CurveFeatures};
use flo_curves::Coord2;
fn main() {
 let cases = [
  ("lower_below", 3.0, 100000000.00000001),
  ("lower_equal", 3.0, 100000000.0),
  ("lower_above", 3.0, 99999999.99999994),
  ("upper_below", 2.9998999899925347, 1.000200020002),
  ("upper_equal", 2.99989998999899976, 1.000200020002),
  ("upper_above", 2.9998999899969756, 1.000200020002),
 ];
 for (name, x, y) in cases {
  let curve = Curve::from_points(Coord2(0.0,0.0),(Coord2(0.0,1.0),Coord2(1.0,1.0)),Coord2(x,y));
  let t = match features_for_curve(&curve,0.01) { CurveFeatures::SingleInflectionPoint(t) => t, other => panic!("{name}: {other:?}") };
  match name { "lower_below"=>assert_eq!(t.to_bits(),0.0001f64.to_bits()-1),"lower_equal"=>assert_eq!(t,0.0001),"lower_above"=>assert_eq!(t.to_bits(),0.0001f64.to_bits()+1),"upper_below"=>assert_eq!(t.to_bits(),0.9999f64.to_bits()-1),"upper_equal"=>assert_eq!(t,0.9999),"upper_above"=>assert_eq!(t.to_bits(),0.9999f64.to_bits()+1),_=>() }
  let output = offset(&curve,0.25,1.5);
  println!("feature,{name},{t:?}");
  println!("case,{name},{},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:?}",output.len(),0.0,1.0,1.0,1.0,x,y,t);
  for (i,c) in output.iter().enumerate(){let p0=c.start_point();let (c1,c2)=c.control_points();let p3=c.end_point();println!("curve,{name},{i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,c1.0,c1.1,c2.0,c2.1,p3.0,p3.1);}
 }
}

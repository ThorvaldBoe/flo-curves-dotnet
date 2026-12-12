use flo_curves::{Coord2, BezierCurveFactory, Coordinate};
use flo_curves::bezier::{Curve, BezierCurve};
fn main() {
    let curve=Curve::from_points(Coord2(0.0,0.0),(Coord2(10.0/3.0,0.0),Coord2(20.0/3.0,0.0)),Coord2(10.0,0.0));
    println!("extremities={:?}", curve.find_extremities());
    let mut t1=0.6f64; let t2=1.0f64;
    let mut p1=curve.point_at_pos(t1); let p2=curve.point_at_pos(t2);
    for step in 1..=60 {
        let distance=p1.distance_to(&p2);
        let midpoint=(t1+t2)/2.0;
        println!("{step},{t1:.17e},{t2:.17e},{distance:.17e},{midpoint:.17e},{}", midpoint==t1 || midpoint==t2);
        if midpoint==t1 || midpoint==t2 { break; }
        t1=midpoint; p1=curve.point_at_pos(t1);
    }
}





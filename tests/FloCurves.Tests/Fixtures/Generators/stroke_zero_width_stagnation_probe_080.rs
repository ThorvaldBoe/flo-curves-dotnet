use flo_curves::bezier::*;
use flo_curves::Coord2;
fn check(name: &str, curve: &Curve<Coord2>) {
    let t2 = 1.0f64;
    let t1 = f64::from_bits(t2.to_bits()-1);
    let t3 = (t1+t2)/2.0;
    let p1 = curve.point_at_pos(t1);
    let p2 = curve.point_at_pos(t2);
    println!("{name},t1={:.17},t2={:.17},t3={:.17},same_endpoint={},p1=({:.17},{:.17}),p2=({:.17},{:.17}),distance={:.17}", t1,t2,t3,t3==t2,p1.0,p1.1,p2.0,p2.1,p1.distance_to(&p2));
}
fn main() {
    let arch=Curve::from_points(Coord2(0.,0.),(Coord2(0.,10.),Coord2(10.,10.)),Coord2(10.,0.));
    let line=Curve::from_points(Coord2(0.,0.),(Coord2(3.,0.),Coord2(7.,0.)),Coord2(10.,0.));
    check("arch",&arch); check("line",&line);
}

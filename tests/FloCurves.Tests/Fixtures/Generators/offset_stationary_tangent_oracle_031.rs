use flo_curves::bezier::*;
use flo_curves::Coord2;
fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 0.0), Coord2(0.0, 0.0)), Coord2(1.0, 0.0));
    for (index, item) in offset(&curve, 0.25, 1.5).iter().enumerate() {
        let p0=item.start_point(); let (p1,p2)=item.control_points(); let p3=item.end_point();
        println!("interior_stationary_tangent,{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
    }
}
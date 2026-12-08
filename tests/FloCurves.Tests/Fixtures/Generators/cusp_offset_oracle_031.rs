use flo_curves::bezier::*;
use flo_curves::Coord2;
fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 0.0), Coord2(1.0, 0.0)), Coord2(0.0, 0.0));
    let output = offset(&curve, 3.0, 17.0);
    println!("offset,some,{}", output.len());
    for (segment, curve) in output.iter().enumerate() {
        let p0 = curve.start_point(); let (p1, p2) = curve.control_points(); let p3 = curve.end_point();
        println!("offset,{segment},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
    }
}

\n
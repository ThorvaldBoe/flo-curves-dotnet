use flo_curves::bezier::*;
use flo_curves::Coord2;

fn main() {
    let scale: f64 = std::env::args().nth(1).expect("scale").parse().unwrap();
    let curve = Curve::from_points(Coord2(0.0, 0.0), (Coord2(scale, 4.0*scale), Coord2(-scale, 3.0*scale)), Coord2(2.0*scale, 0.0));
    let output = offset(&curve, 0.1*scale, 0.5*scale);
    println!("scale={scale:.17e}, count={}", output.len());
    for (index, curve) in output.iter().enumerate() {
        let p0 = curve.start_point(); let (p1, p2) = curve.control_points(); let p3 = curve.end_point();
        println!("{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}", p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1);
    }
}

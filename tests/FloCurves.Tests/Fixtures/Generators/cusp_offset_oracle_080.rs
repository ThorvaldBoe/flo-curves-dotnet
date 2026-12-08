use flo_curves::bezier::*;
use flo_curves::Coord2;
fn curve() -> Curve<Coord2> {
    Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 0.0), Coord2(1.0, 0.0)), Coord2(0.0, 0.0))
}
fn emit(method: &str, output: Option<Vec<Curve<Coord2>>>) {
    match output {
        None => println!("{method},none,0"),
        Some(curves) => {
            println!("{method},some,{}", curves.len());
            for (segment, curve) in curves.iter().enumerate() {
                let (p0, (p1, p2), p3) = curve.all_points();
                println!("{method},{segment},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
            }
        }
    }
}
fn main() {
    let c = curve();
    emit("offset", Some(offset(&c, 3.0, 17.0)));
    emit("scaling", Some(offset_scaling(&c, 3.0, 17.0)));
    emit("sampling", offset_lms_sampling(&c, |t| 3.0 + 14.0*t, |_| 0.0, 16, 0.01));
    // Run the adaptive subdivision API in a separately time-limited process.
}

\n
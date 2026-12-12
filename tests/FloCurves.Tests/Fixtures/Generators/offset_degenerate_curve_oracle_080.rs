use flo_curves::bezier::{offset, BezierCurve, Curve};
use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;

fn main() {
    let curve = Curve::from_points(Coord2(1.0, 1.0), (Coord2(1.0, 1.0), Coord2(1.0, 1.0)), Coord2(1.0, 1.0));
    for (name, start, end) in [("zero", 0.0, 0.0), ("varying", 0.25, 1.5)] {
        let output = offset(&curve, start, end);
        println!("case,{name},{start:.17},{end:.17},{}", output.len());
        for (index, segment) in output.iter().enumerate() {
            let (c1, c2) = segment.control_points();
            let points = [segment.start_point(), c1, c2, segment.end_point()];
            print!("segment,{name},{index}");
            for point in points { print!(",{:.17},{:.17}", point.0, point.1); }
            println!();
        }
    }
}

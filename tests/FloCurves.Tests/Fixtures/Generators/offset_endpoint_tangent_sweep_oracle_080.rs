use flo_curves::bezier::{offset, BezierCurve, Curve};
use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;

fn main() {
    let epsilons = [0.0, 1e-2, 1e-3, 1e-4, 9e-5, 8e-5, 7e-5, 6e-5, 5e-5, 2e-5, 1e-5,
                    1e-6, 1e-7, 8e-8, 5e-8, 2e-8, 1e-8, 1e-9];
    for side in ["start", "end"] {
        for epsilon in epsilons {
            let name = format!("{side}_{epsilon:.0e}");
            let curve = if side == "start" {
                Curve::from_points(Coord2(0.0, 0.0), (Coord2(epsilon, 0.0), Coord2(1.0, 1.0)), Coord2(2.0, 0.0))
            } else {
                Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 1.0), Coord2(2.0 - epsilon, 0.0)), Coord2(2.0, 0.0))
            };
            let output = offset(&curve, 0.25, 1.5);
            println!("case,{name},{epsilon:.17},{}", output.len());
            for (index, segment) in output.iter().enumerate() {
                let (c1, c2) = segment.control_points();
                let points = [segment.start_point(), c1, c2, segment.end_point()];
                print!("segment,{name},{index}");
                for point in points { print!(",{:.17},{:.17}", point.0, point.1); }
                println!();
            }
        }
    }
}

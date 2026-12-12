use flo_curves::bezier::{offset, BezierCurve, Curve};
use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;

fn curve(name: &str) -> Curve<Coord2> {
    match name {
        "zero_start_tangent" => Curve::from_points(Coord2(0.0, 0.0), (Coord2(0.0, 0.0), Coord2(1.0, 1.0)), Coord2(2.0, 0.0)),
        "zero_end_tangent" => Curve::from_points(Coord2(0.0, 0.0), (Coord2(1.0, 1.0), Coord2(2.0, 0.0)), Coord2(2.0, 0.0)),
        _ => unreachable!(),
    }
}

fn main() {
    for name in ["zero_start_tangent", "zero_end_tangent"] {
        let output = offset(&curve(name), 0.25, 1.5);
        println!("case,{name},0.25000000000000000,1.50000000000000000,{}", output.len());
        for (index, segment) in output.iter().enumerate() {
            let (c1, c2) = segment.control_points();
            let points = [segment.start_point(), c1, c2, segment.end_point()];
            print!("segment,{name},{index}");
            for point in points { print!(",{:.17},{:.17}", point.0, point.1); }
            println!();
        }
    }
}

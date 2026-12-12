use flo_curves::bezier::{offset_scaling, BezierCurve, Curve};
use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;

fn curve(reverse: bool) -> Curve<Coord2> {
    if reverse {
        Curve::from_points(Coord2(249.0, 136.0), (Coord2(73.0, 221.0), Coord2(292.0, 199.0)), Coord2(148.0, 151.0))
    } else {
        Curve::from_points(Coord2(148.0, 151.0), (Coord2(292.0, 199.0), Coord2(73.0, 221.0)), Coord2(249.0, 136.0))
    }
}

fn main() {
    for (name, reverse) in [("forward", false), ("reverse", true)] {
        let output = offset_scaling(&curve(reverse), 0.25, 1.5);
        for (index, segment) in output.iter().enumerate() {
            let start = segment.start_point();
            let (c1, c2) = segment.control_points();
            let end = segment.end_point();
            println!("{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, c1.0, c1.1, c2.0, c2.1, end.0, end.1);
        }
    }
}

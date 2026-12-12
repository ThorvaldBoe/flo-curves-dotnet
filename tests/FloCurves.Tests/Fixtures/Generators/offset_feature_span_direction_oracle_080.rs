use flo_curves::bezier::{offset_scaling, BezierCurve, Curve};
use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;

fn curve(reverse: bool) -> Curve<Coord2> {
    if reverse {
        Curve::from_points(Coord2(-5.0, -2.0), (Coord2(-3.0, 0.0), Coord2(-4.0, 0.0)), Coord2(0.0, 0.0))
    } else {
        Curve::from_points(Coord2(0.0, 0.0), (Coord2(-4.0, 0.0), Coord2(-3.0, 0.0)), Coord2(-5.0, -2.0))
    }
}

fn main() {
    for (name, reverse) in [("forward", false), ("reverse", true)] {
        let output = offset_scaling(&curve(reverse), 0.25, 1.5);
        for (index, segment) in output.iter().enumerate() {
            let start = segment.start_point();
            let (c1, c2) = segment.control_points();
            let end = segment.end_point();
            println!("{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}", start.0,start.1,c1.0,c1.1,c2.0,c2.1,end.0,end.1);
        }
    }
}



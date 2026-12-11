use flo_curves::bezier::{offset_scaling, BezierCurve, BezierCurveFactory, Curve};
use flo_curves::Coord2;

fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0),
        (Coord2(0.0, 10.0), Coord2(10.0, 10.0)), Coord2(10.0, 0.0));
    let output = offset_scaling(&curve, 2.0, 5.0);

    println!("segment,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for (index, segment) in output.iter().enumerate() {
        let start = segment.start_point();
        let (control1, control2) = segment.control_points();
        let end = segment.end_point();
        println!("{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}

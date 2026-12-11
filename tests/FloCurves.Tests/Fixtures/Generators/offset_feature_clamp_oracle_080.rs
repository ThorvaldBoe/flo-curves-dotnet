use flo_curves::bezier::{features_for_curve, offset_scaling, BezierCurve, BezierCurveFactory, Curve, CurveFeatures};
use flo_curves::Coord2;

fn main() {
    let cases = [
        ("start_below", Coord2(0.63791490493020397, -1.44990554983935205), Coord2(1.36233569312863700, -3.09661067407420409)),
        ("start_above", Coord2(1.22227831106487539, -0.16747615332819299), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_adjacent_below", Coord2(1.22227831106487539, -0.16748132601572824), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_adjacent_above", Coord2(1.22227831106487539, -0.16748132601572821), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_equal", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("end_below", Coord2(1.61642551638785825, 0.67050817696899090), Coord2(1.48851348909441450, 0.53147330907909662)),
        ("end_equal", Coord2(1.61642551638785825, 0.67052508672741051), Coord2(1.48851348909441450, 0.53147330907909662)),
        ("end_above", Coord2(1.19778308204111772, 0.39662864590117941), Coord2(1.10708971906780063, 0.21484163898357833)),
    ];
    for (name, p1, p2) in cases {
        let (start, end) = if name == "start_equal" { (Coord2(0.0, 0.0), Coord2(3.0, 100000000.0)) } else { (Coord2(0.0, 0.0), Coord2(1.0, 0.0)) };
        let curve = Curve::from_points(start, (p1, p2), end);
        let t = match features_for_curve(&curve, 0.01) {
            CurveFeatures::SingleInflectionPoint(t) => t,
            other => panic!("unexpected feature for {name}: {other:?}"),
        };
        let output = offset_scaling(&curve, 0.25, 1.5);
        println!("feature,{name},{t:.17}");
        println!("case,{name},{},{:.17},{:.17},{:.17},{:.17},{:.17}", output.len(), p1.0, p1.1, p2.0, p2.1, t);
        for (index, segment) in output.iter().enumerate() {
            let (p0, (c1, c2), p3) = segment.all_points();
            println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                p0.0, p0.1, c1.0, c1.1, c2.0, c2.1, p3.0, p3.1);
        }
    }
}
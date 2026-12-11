use flo_curves::bezier::{features_for_curve, offset_scaling, BezierCurve, BezierCurveFactory, Curve, CurveFeatures};
use flo_curves::Coord2;

fn main() {
    let cases = [
        ("start_below", Coord2(0.63791490493020397, -1.44990554983935205), Coord2(1.36233569312863700, -3.09661067407420409)),
        ("start_above", Coord2(1.22227831106487539, -0.16747615332819299), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_adjacent_below", Coord2(1.22227831106487539, -0.16748132601572824), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_adjacent_above", Coord2(1.22227831106487539, -0.16748132601572821), Coord2(1.35264240546362569, -0.18535802632079790)),
        ("start_equal", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("start_ulp_below", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("start_ulp_above", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("end_below", Coord2(1.61642551638785825, 0.67050817696899090), Coord2(1.48851348909441450, 0.53147330907909662)),
        ("end_equal", Coord2(1.61642551638785825, 0.67052508672741051), Coord2(1.48851348909441450, 0.53147330907909662)),
        ("end_ulp_below", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("end_ulp_above", Coord2(0.0, 1.0), Coord2(1.0, 1.0)),
        ("end_above", Coord2(1.19778308204111772, 0.39662864590117941), Coord2(1.10708971906780063, 0.21484163898357833)),
    ];
    for (name, p1, p2) in cases {
        let end_y = match name { "start_ulp_below" => 100000000.00000001, "start_ulp_above" => 99999999.99999994, _ => 100000000.0 };
        let end = match name {
            "start_equal" | "start_ulp_below" | "start_ulp_above" => Coord2(3.0, end_y),
            "end_ulp_below" => Coord2(2.9998999899925347, 1.000200020002),
            "end_ulp_above" => Coord2(2.9998999899969756, 1.000200020002),
            _ => Coord2(1.0, 0.0),
        };
        let start = Coord2(0.0, 0.0);
        let curve = Curve::from_points(start, (p1, p2), end);
        let t = match features_for_curve(&curve, 0.01) {
            CurveFeatures::SingleInflectionPoint(t) => t,
            other => panic!("unexpected feature for {name}: {other:?}"),
        };
        match name {
            "start_equal" => assert_eq!(t, 0.0001),
            "start_ulp_below" => assert_eq!(t.to_bits(), 0.0001f64.to_bits() - 1),
            "start_ulp_above" => assert_eq!(t.to_bits(), 0.0001f64.to_bits() + 1),
            "end_ulp_below" => assert_eq!(t.to_bits(), 0.9999f64.to_bits() - 1),
            "end_ulp_above" => assert_eq!(t.to_bits(), 0.9999f64.to_bits() + 1),
            _ => {},
        }
        let output = offset_scaling(&curve, 0.25, 1.5);
        println!("feature,{name},{t:?}");
        println!("case,{name},{},{:.17},{:.17},{:.17},{:.17},{:?}", output.len(), p1.0, p1.1, p2.0, p2.1, t);
        for (index, segment) in output.iter().enumerate() {
            let (p0, (c1, c2), p3) = segment.all_points();
            println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                p0.0, p0.1, c1.0, c1.1, c2.0, c2.1, p3.0, p3.1);
        }
    }
}
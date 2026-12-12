use flo_curves::bezier::{features_for_curve, offset, offset_scaling, BezierCurve, BezierCurveFactory, Curve, CurveFeatures};
use flo_curves::Coord2;
fn main() {
    for (name, t) in [("near_below", 0.000099f64), ("near_above", 0.000101f64)] {
        let other = 0.5f64;
        let a = -1.0 / (t * other);
        let b = -a * (t + other);
        let end = Coord2(3.0 - b, a + b);
        let curve = Curve::from_points(Coord2(0.0, 0.0), (Coord2(0.0, 1.0), Coord2(1.0, 1.0)), end);
        let (first, second) = match features_for_curve(&curve, 0.01) {
            CurveFeatures::DoubleInflectionPoint(a, b) => (a, b),
            other => panic!("{name}: {other:?}"),
        };
        assert!(if name == "near_below" { second < 0.0001 } else { second > 0.0001 });
        println!("feature,{name},{first:?},{second:?}");
        for (api, output) in [("offset", offset(&curve,0.25,1.5)),("scaling",offset_scaling(&curve,0.25,1.5))] {
            println!("case,{name},{api},{},{:.17},{:.17}",output.len(),end.0,end.1);
            for (index, segment) in output.iter().enumerate() {
                let (p0,(c1,c2),p3)=segment.all_points();
                println!("curve,{name},{api},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,c1.0,c1.1,c2.0,c2.1,p3.0,p3.1);
            }
        }
    }
}

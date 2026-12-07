use flo_curves::bezier::*;
use flo_curves::geo::*;
use flo_curves::Coord2;

fn curve(points: [(f64, f64); 4]) -> Curve<Coord2> {
    Curve::from_points(Coord2(points[0].0, points[0].1),
        (Coord2(points[1].0, points[1].1), Coord2(points[2].0, points[2].1)),
        Coord2(points[3].0, points[3].1))
}

fn emit(id: usize, method: &str, curves: Vec<Curve<Coord2>>) {
    if curves.is_empty() {
        println!("{id},{method},0");
        return;
    }
    for (segment, curve) in curves.iter().enumerate() {
        let (p0, (p1, p2), p3) = curve.all_points();
        println!("{id},{method},{segment},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
    }
}

fn main() {
    let inputs: [[(f64, f64); 4]; 4] = [
        [(0.,0.),(3.,0.),(7.,0.),(10.,0.)],
        [(110.,110.),(110.,300.),(500.,300.),(500.,110.)],
        [(0.,0.),(0.,100.),(100.,-100.),(100.,0.)],
        [(534.170654296875,832.8574829101563),(534.3781127929688,832.078369140625),(534.73828125,832.8485107421875),(534.170654296875,832.8574829101563)],
    ];
    for (id, points) in inputs.into_iter().enumerate() {
        let c = curve(*points);
        emit(id, "offset", offset(&c, 3.0, 17.0));
        emit(id, "scaling", offset_scaling(&c, 3.0, 17.0));
        emit(id, "sampling", offset_lms_sampling(&c, |t| 3.0 + 14.0*t, |_| 0.0, 16, 0.01).unwrap_or_default());
        emit(id, "subdivisions", offset_lms_subdivisions(&c, |t| 3.0 + 14.0*t, |_| 0.0, &SubdivisionOffsetOptions::default()).unwrap_or_default());
    }
}

// Generated with flo_curves 0.3.1 at tag commit fccd933942532562557be2a61a706ebc0a1f1888 (roots 0.0.6).
use flo_curves::{BezierCurveFactory, Coord2};
use flo_curves::bezier::{curve_intersects_curve_clip, Curve};

fn curve(points: [(f64, f64); 4]) -> Curve<Coord2> {
    Curve::from_points(Coord2(points[0].0, points[0].1),
        (Coord2(points[1].0, points[1].1), Coord2(points[2].0, points[2].1)),
        Coord2(points[3].0, points[3].1))
}

fn emit(name: &str, first: &Curve<Coord2>, second: &Curve<Coord2>) {
    let hits = curve_intersects_curve_clip(first, second, 0.01);
    print!("{name},{}", hits.len());
    for (first_t, second_t) in hits { print!(",{first_t:.17e},{second_t:.17e}"); }
    println!();
}

fn main() {
    // The curves share (0,0) at first.end / second.start with a common horizontal tangent.
    let first = curve([(-1.0,0.0),(-2.0/3.0,0.0),(-1.0/3.0,0.0),(0.0,0.0)]);
    let second = curve([(0.0,0.0),(1.0/3.0,0.0),(2.0/3.0,1.0/3.0),(1.0,1.0)]);
    emit("end-start", &first, &second);
    emit("start-end", &second, &first);
}

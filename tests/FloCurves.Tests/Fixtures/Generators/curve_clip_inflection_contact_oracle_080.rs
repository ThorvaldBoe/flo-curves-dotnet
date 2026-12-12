// Generated with flo_curves 0.8.0 from the published archive and roots 0.0.8.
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
    // y=(2t-1)^3 has a horizontal inflection tangent at its contact with y=0.
    let inflection = curve([(-1.0,-1.0),(-1.0/3.0,1.0),(1.0/3.0,-1.0),(1.0,1.0)]);
    let tangent = curve([(-1.0,0.0),(-1.0/3.0,0.0),(1.0/3.0,0.0),(1.0,0.0)]);
    emit("forward", &inflection, &tangent);
    emit("reverse", &tangent, &inflection);
}

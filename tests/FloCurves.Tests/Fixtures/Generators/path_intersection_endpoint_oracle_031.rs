use flo_curves::*;
use flo_curves::bezier::path::*;

fn emit(name: &str, path: &SimpleBezierPath, start: Coord2, end: Coord2) {
    let line = (start, end);
    let line_hits = path_intersects_line(path, &line).collect::<Vec<_>>();
    println!("case,line,{name},{}", line_hits.len());
    for (segment, curve_t, line_t) in line_hits {
        println!("hit,line,{name},{segment},{curve_t:.17},{line_t:.17}");
    }

    let ray_hits = path_intersects_ray(path, &line).collect::<Vec<_>>();
    println!("case,ray,{name},{}", ray_hits.len());
    for (segment, curve_t, line_t) in ray_hits {
        println!("hit,ray,{name},{segment},{curve_t:.17},{line_t:.17}");
    }
}

fn main() {
    // This explicit cubic matches a vertical line segment while matching C# path controls exactly.
    let path: SimpleBezierPath = (
        Coord2(2.0, -1.0),
        vec![(Coord2(2.0, -0.3332), Coord2(2.0, 0.3334), Coord2(2.0, 1.0))],
    );
    let epsilon = 1.0e-9;
    let cases = [
        ("start_forward", Coord2(2.0, 0.0), Coord2(3.0, 0.0)),
        ("end_forward", Coord2(1.0, 0.0), Coord2(2.0, 0.0)),
        ("start_reverse", Coord2(2.0, 0.0), Coord2(1.0, 0.0)),
        ("end_reverse", Coord2(3.0, 0.0), Coord2(2.0, 0.0)),
        ("before_crossing", Coord2(1.0, 0.0), Coord2(2.0 - epsilon, 0.0)),
        ("after_crossing", Coord2(2.0 + epsilon, 0.0), Coord2(3.0, 0.0)),
    ];

    for (name, start, end) in cases {
        emit(name, &path, start, end);
    }
}

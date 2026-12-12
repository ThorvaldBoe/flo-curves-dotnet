use flo_curves::bezier::path::{path_intersects_ray, BezierPathBuilder, SimpleBezierPath};
use flo_curves::geo::Coord2;

fn encode(value: f64) -> String {
    format!("{:016X}", value.to_bits())
}

fn emit(name: &str, path: &SimpleBezierPath, ray: (Coord2, Coord2)) {
    let hits: Vec<_> = path_intersects_ray(path, &ray).collect();
    println!("case,{name},{}", hits.len());
    for (ordinal, (section, curve_t, line_t)) in hits.iter().enumerate() {
        println!("hit,{name},{ordinal},{section},{},{}", encode(*curve_t), encode(*line_t));
    }
}

fn main() {
    let zigzag = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-1.0, -2.0))
        .line_to(Coord2(0.0, 2.0))
        .line_to(Coord2(1.0, -2.0))
        .line_to(Coord2(2.0, 2.0))
        .line_to(Coord2(3.0, -2.0))
        .build();
    emit("multi_section_forward", &zigzag, (Coord2(-2.0, 0.0), Coord2(4.0, 0.0)));
    emit("multi_section_reversed", &zigzag, (Coord2(4.0, 0.0), Coord2(-2.0, 0.0)));

    let horizontal = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 0.0))
        .line_to(Coord2(4.0, 0.0))
        .build();
    emit("query_start_endpoint", &horizontal, (Coord2(0.0, 0.0), Coord2(0.0, 1.0)));
    emit("query_end_endpoint", &horizontal, (Coord2(0.0, -1.0), Coord2(0.0, 0.0)));
    emit("zero_length_query", &horizontal, (Coord2(2.0, 0.0), Coord2(2.0, 0.0)));
}

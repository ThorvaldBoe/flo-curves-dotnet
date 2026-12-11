use flo_curves::bezier::*;
use flo_curves::Coord2;

fn main() {
    let curve = Curve::from_points(Coord2(0.0, 0.0),
        (Coord2(0.18, -0.24), Coord2(0.62, -0.24)), Coord2(0.8, 0.0));
    let cases = [
        ("constant", 2.0, 2.0),
        ("varying", 2.0, 6.0),
        ("crosses_zero", -2.0, 3.0),
    ];

    for (name, initial, final_offset) in cases {
        let output = offset(&curve, initial, final_offset);
        println!("case,{name},{initial:.17},{final_offset:.17},{}", output.len());
        for (index, segment) in output.iter().enumerate() {
            let start = segment.start_point();
            let (control1, control2) = segment.control_points();
            let end = segment.end_point();
            println!("curve,{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
        }
    }
}

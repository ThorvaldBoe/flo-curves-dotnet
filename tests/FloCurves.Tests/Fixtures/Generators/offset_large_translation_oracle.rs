use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::io::Write;
use std::process;
use std::thread;
use std::time::Duration;

fn main() {
    thread::spawn(|| {
        thread::sleep(Duration::from_secs(15));
        eprintln!("PROBE_TIMEOUT_15S");
        process::exit(124);
    });
    let origin = 281_474_976_710_656.0f64; // 2^48; binary64 spacing is 0.0625.
    let curve = Curve::from_points(
        Coord2(origin, -origin),
        (Coord2(origin, -origin + 16.0), Coord2(origin + 16.0, -origin + 16.0)),
        Coord2(origin + 16.0, -origin),
    );
    println!("START translated_arch width=0.5..1.5");
    std::io::stdout().flush().unwrap();
    let output = offset(&curve, 0.5, 1.5);
    println!("case,0,0.5,1.5,{}", output.len());
    for (index, segment) in output.iter().enumerate() {
        let start = segment.start_point();
        let (control1, control2) = segment.control_points();
        let end = segment.end_point();
        println!("curve,0,{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
    }
}


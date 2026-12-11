use flo_curves::bezier::path::*;
use flo_curves::bezier::*;
use flo_curves::Coord2;
use std::io::Write;
use std::process;
use std::thread;
use std::time::Duration;

fn main() {
    let case = std::env::args().nth(1).unwrap_or_else(|| "zero".to_string());
    thread::spawn(|| {
        thread::sleep(Duration::from_secs(15));
        eprintln!("PROBE_TIMEOUT_15S");
        process::exit(124);
    });
    let arch = (Coord2(0.0, 0.0), vec![(Coord2(0.0, 10.0), Coord2(10.0, 10.0), Coord2(10.0, 0.0))]);
    let width = match case.as_str() {
        "zero" => 0.0,
        "negative" => -2.0,
        "positive" => 2.0,
        _ => panic!("unknown case {case}"),
    };
    println!("START {case} width={width}");
    std::io::stdout().flush().unwrap();
    let output = stroke_path::<SimpleBezierPath, Coord2>(&arch, width, &StrokeOptions::default());
    println!("DONE {case} paths={}", output.len());
}

use flo_curves::bezier::path::*;
use flo_curves::Coord2;

fn number(value: f64) -> String {
    if value.is_nan() { "NaN".to_string() } else { format!("{value:.17e}") }
}

fn main() {
    for scale in [1e-156_f64, 2e-157_f64, 1e-157_f64, 1e-160_f64, 1e-162_f64] {
        let arch = (
            Coord2(0.0, 0.0),
            vec![(
                Coord2(0.0, 10.0 * scale),
                Coord2(10.0 * scale, 10.0 * scale),
                Coord2(10.0 * scale, 0.0),
            )],
        );
        let output = stroke_path::<SimpleBezierPath, Coord2>(&arch, 0.0, &StrokeOptions::default());
        println!("case,{},{},{}", number(scale), output.len(), output.first().map_or(0, |path| path.1.len()));
        for (path_index, path) in output.iter().enumerate() {
            println!("path,{},{},{},{}", number(scale), path_index, number(path.0.0), number(path.0.1));
            let mut start = path.0;
            for (segment_index, segment) in path.1.iter().enumerate() {
                println!("segment,{},{},{},{},{},{},{},{},{},{},{}",
                    number(scale), path_index, segment_index,
                    number(start.0), number(start.1),
                    number(segment.0.0), number(segment.0.1),
                    number(segment.1.0), number(segment.1.1),
                    number(segment.2.0), number(segment.2.1));
                start = segment.2;
            }
        }
    }
}

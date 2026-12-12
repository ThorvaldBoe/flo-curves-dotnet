use flo_curves::bezier::path::*;
use flo_curves::bezier::*;
use flo_curves::Coord2;

fn emit(name: &str, path: &SimpleBezierPath, width: f64, options: StrokeOptions) {
    let output = stroke_path::<SimpleBezierPath, Coord2>(path, width, &options);
    println!("case,{name},{}", output.len());

    for (path_index, path) in output.iter().enumerate() {
        println!("path,{name},{path_index},{:.17},{:.17},{}",
            path.start_point().0, path.start_point().1, path.points().count());
        let mut start = path.start_point();
        for (segment_index, (control1, control2, end)) in path.points().enumerate() {
            println!("segment,{name},{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = end;
        }
    }
}

fn main() {
    let empty = (Coord2(0.0, 0.0), vec![]);
    emit("empty_default", &empty, 2.0, StrokeOptions::default());
    emit("empty_zero_width", &empty, 0.0, StrokeOptions::default());
    emit("empty_negative_width", &empty, -2.0, StrokeOptions::default());

    let arch = (Coord2(0.0, 0.0), vec![(Coord2(0.0, 10.0), Coord2(10.0, 10.0), Coord2(10.0, 0.0))]);
    emit("arch_default", &arch, 2.0, StrokeOptions::default());
    emit("arch_tight_accuracy", &arch, 2.0,
        StrokeOptions::default().with_accuracy(0.01));
    emit("arch_next_accuracy", &arch, 2.0,
        StrokeOptions::default().with_accuracy(f64::from_bits(0.01_f64.to_bits() + 1)));
    emit("arch_infinite_accuracy", &arch, 2.0,
        StrokeOptions::default().with_accuracy(f64::INFINITY));
    emit("arch_infinite_width", &arch, f64::INFINITY, StrokeOptions::default());
    emit("arch_zero_min_sample", &arch, 2.0,
        StrokeOptions::default().with_min_sample_distance(0.0));
    emit("arch_infinite_min_sample", &arch, 2.0,
        StrokeOptions::default().with_min_sample_distance(f64::INFINITY));

    let small_arch = (Coord2(0.0, 0.0), vec![(Coord2(0.0, 0.1), Coord2(0.1, 0.1), Coord2(0.1, 0.0))]);
    let tight_fit = StrokeOptions::default().with_accuracy(0.00001);
    emit("small_arch_min_default", &small_arch, 0.02,
        tight_fit.with_min_sample_distance(0.1));
    emit("small_arch_min_zero", &small_arch, 0.02,
        tight_fit.with_min_sample_distance(0.0));
}

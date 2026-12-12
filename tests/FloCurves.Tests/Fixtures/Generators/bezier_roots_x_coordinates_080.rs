use flo_curves::bezier::roots::find_bezier_roots;
use flo_curves::geo::Coord2;
use std::io::{self, Write};

fn emit<const N: usize>(name: &str, x: [f64; N], y: [f64; N]) {
    let points = std::array::from_fn(|index| Coord2(x[index], y[index]));
    let roots = find_bezier_roots::<Coord2, N>(points);
    let xs = x.iter().map(|value| format!("{value:.17e}")).collect::<Vec<_>>().join(";");
    let ys = y.iter().map(|value| format!("{value:.17e}")).collect::<Vec<_>>().join(";");
    let encoded_roots = roots.iter().map(|value| format!("{value:.17e}")).collect::<Vec<_>>().join(";");
    println!("{name},{xs},{ys},{encoded_roots}");
    io::stdout().flush().unwrap();
}

fn main() {
    println!("case_id,control_x,control_y,roots");
    emit("affine_line", [-4.0, 6.0], [-1.0, 1.0]);
    emit("nonuniform_cubic", [0.0, 0.01, 0.02, 1.0], [-1.0, -1.0, 1.0, 1.0]);
    emit("descending_cubic", [1.0, 0.9, 0.2, 0.0], [-1.0, -1.0, 1.0, 1.0]);
    emit("offset_cubic", [1.0e6, 1.0e6 + 0.01, 1.0e6 + 2.0, 1.0e6 + 100.0], [-2.0, -0.1, 0.1, 3.0]);
    emit("alternating_six", [-2.0, -1.7, -0.5, 0.1, 3.0, 6.0], [1.0, -1.0, 1.0, -1.0, 1.0, -1.0]);
    emit("irregular_eight", [0.0, 0.001, 0.003, 0.006, 0.02, 0.4, 0.9, 2.0], [-1.0, 0.5, -0.7, 0.8, -0.9, 1.0, -1.0, 1.0]);
}
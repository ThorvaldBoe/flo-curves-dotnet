use flo_curves::bezier::roots::{find_x_intercept_newton_raphson, polynomial_to_bezier};
use flo_curves::geo::Coord2;
use smallvec::SmallVec;

fn emit(name: &str, points: Vec<f64>, guess: f64) {
    let result = find_x_intercept_newton_raphson(SmallVec::<[f64; 4]>::from_vec(points), guess);
    println!("{name},{guess:.17e},{result:.17e}");
}

fn main() {
    emit("constant_singular", vec![1.0, 1.0], 0.375);
    emit("zero_at_seed", vec![0.0, 1.0], 0.0);
    emit("threshold_equal", vec![1.0e-10, 1.0 + 1.0e-10], 0.0);
    let just_above = f64::from_bits(1.0e-10f64.to_bits() + 1);
    emit("threshold_above", vec![just_above, 1.0 + just_above], 0.0);
    let cubic = polynomial_to_bezier::<Coord2, 4>([2.0, -2.0, 0.0, 1.0]);
    emit("thirty_step_cycle", cubic.iter().map(|point| point.1).collect(), 0.0);
    let high_degree = polynomial_to_bezier::<Coord2, 8>([
        -0.37, 1.0, -5.18, 14.0, -18.13, 49.0, -13.32, 36.0,
    ]);
    emit("high_degree_spilled", high_degree.iter().map(|point| point.1).collect(), 0.1);
    emit("nan_seed", vec![f64::NAN, 1.0], 0.25);
}

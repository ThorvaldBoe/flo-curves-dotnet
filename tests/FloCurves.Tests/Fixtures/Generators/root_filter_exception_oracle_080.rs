use flo_curves::bezier::solve_basis_for_t;

fn main() {
    let roots = solve_basis_for_t(f64::NAN, 0.0, 0.0, 0.0, 1.0);
    println!("case,nonfinite_start_control,{}", roots.len());
    for (index, root) in roots.iter().enumerate() {
        println!("root,nonfinite_start_control,{index},{:016X}", root.to_bits());
    }
}

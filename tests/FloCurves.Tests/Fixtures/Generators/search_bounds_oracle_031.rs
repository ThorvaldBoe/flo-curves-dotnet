use flo_curves::bezier;

fn main() {
    let targets = [-1.5, -1.0, 0.0, 0.5, 1.0, 1.5, 2.0, 2.5, 3.0, 4.0, 5.0];
    for (case_id, target) in targets.iter().copied().enumerate() {
        let values = bezier::search_bounds4(0.01, 1.0, -2.0, 3.0, 4.0, |min, max| min < target && max > target);
        print!("case,{case_id},{target:.17},{}", values.len());
        for value in values {
            print!(",{value:.17}");
        }
        println!();
    }
}

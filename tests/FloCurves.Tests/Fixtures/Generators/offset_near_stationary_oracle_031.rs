use flo_curves::bezier::*;
use flo_curves::Coord2;
fn main() {
    let cases = [
        ("near_stationary_1e-3", 1e-3, 0.25, 1.5),
        ("near_stationary_1e-6", 1e-6, 0.25, 1.5),
        ("near_stationary_1e-9", 1e-9, 0.25, 1.5),
        ("near_stationary_1e-10", 1e-10, 0.25, 1.5),
        ("near_stationary_1e-12", 1e-12, 0.25, 1.5),
        ("near_stationary_1e-14", 1e-14, 0.25, 1.5),
        ("near_stationary_1e-15", 1e-15, 0.25, 1.5),
        ("near_stationary_2p220446049250313e-16", 2.220446049250313e-16, 0.25, 1.5),
        ("signed_reverse_1e-9", 1e-9, 1.5, -0.25),
        ("signed_crossing_1e-12", 1e-12, -0.25, 1.5),
        ("signed_negative_ulp", 2.220446049250313e-16, -1.5, -0.25),
    ];
    for (name, epsilon, initial, final_offset) in cases {
        let curve = Curve::from_points(Coord2(0.0,0.0), (Coord2(1.0,0.0), Coord2(0.0,epsilon)), Coord2(1.0,0.0));
        for (index, item) in offset(&curve,initial,final_offset).iter().enumerate() {
            let p0=item.start_point(); let (p1,p2)=item.control_points(); let p3=item.end_point();
            println!("{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
        }
    }
}

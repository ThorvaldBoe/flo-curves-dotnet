use flo_curves::bezier::*;
use flo_curves::Coord2;
fn main() {
    let cases = [
        ("near_stationary_1e-3", 1e-3),
        ("near_stationary_1e-6", 1e-6),
        ("near_stationary_1e-9", 1e-9),
        ("near_stationary_1e-10", 1e-10),
        ("near_stationary_1e-12", 1e-12),
        ("near_stationary_1e-14", 1e-14),
        ("near_stationary_1e-15", 1e-15),
        ("near_stationary_2p220446049250313e-16", 2.220446049250313e-16),
    ];
    for (name, epsilon) in cases {
        let curve = Curve::from_points(Coord2(0.0,0.0), (Coord2(1.0,0.0), Coord2(0.0,epsilon)), Coord2(1.0,0.0));
        for (index, item) in offset(&curve,0.25,1.5).iter().enumerate() {
            let p0=item.start_point(); let (p1,p2)=item.control_points(); let p3=item.end_point();
            println!("{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
        }
    }
}
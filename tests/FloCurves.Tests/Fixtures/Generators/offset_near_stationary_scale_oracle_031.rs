use flo_curves::bezier::*;
use flo_curves::Coord2;
fn main() {
    let cases = [
        ("near_stationary_scale_1e-150", 1e-150, 1e-162, 0.25e-150, 1.5e-150),
        ("near_stationary_scale_1e150", 1e150, 1e138, 0.25e150, 1.5e150),
    ];
    for (name, scale, epsilon, initial, final_offset) in cases {
        let curve = Curve::from_points(Coord2(0.0,0.0), (Coord2(scale,0.0), Coord2(0.0,epsilon)), Coord2(scale,0.0));
        for (index, item) in offset(&curve,initial,final_offset).iter().enumerate() {
            let p0=item.start_point(); let (p1,p2)=item.control_points(); let p3=item.end_point();
            println!("{name},{index},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
        }
    }
}

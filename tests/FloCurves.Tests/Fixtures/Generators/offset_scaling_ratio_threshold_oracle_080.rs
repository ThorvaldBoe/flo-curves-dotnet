use flo_curves::bezier::*;
use flo_curves::Coord2;

fn emit(name: &str, curve: Curve<Coord2>) {
    for (index, item) in offset_scaling(&curve, 0.25, 1.5).iter().enumerate() {
        let (p0, (p1, p2), p3) = item.all_points();
        println!("{name},{index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            p0.0, p0.1, p1.0, p1.1, p2.0, p2.1, p3.0, p3.1);
    }
}

fn main() {
    println!("case,segment,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y");
    for (name, end_tangent_x) in [("above", 0.005), ("below", 0.0051)] {
        let curve = Curve::from_points(
            Coord2(0.0, 0.0),
            (Coord2(3.0, 0.0), Coord2(10.0 - end_tangent_x, 9.0)),
            Coord2(10.0, 10.0),
        );
        emit(name, curve);
    }

    let end_y = 38.999999999999595;
    let equality_curve = Curve::from_points(
        Coord2(0.0, 0.0),
        (Coord2(3.0, 0.0), Coord2(119.0, end_y - 0.75)),
        Coord2(120.0, end_y),
    );
    emit("equal", equality_curve);
}

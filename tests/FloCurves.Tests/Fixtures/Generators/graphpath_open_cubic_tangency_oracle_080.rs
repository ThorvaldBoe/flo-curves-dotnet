use flo_curves::*;
use flo_curves::bezier::path::*;

fn curve(upper: bool, reverse: bool) -> SimpleBezierPath {
    // x(t)=t and y(t)=+/- (t-0.5)^2. The curves have an exact
    // second-order interior contact at (0.5, 0.0), without crossing.
    let sign = if upper { 1.0 } else { -1.0 };
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, sign * 0.25))
        .curve_to((Coord2(1.0 / 3.0, sign * -1.0 / 12.0),
                   Coord2(2.0 / 3.0, sign * -1.0 / 12.0)),
                  Coord2(1.0, sign * 0.25))
        .build();
    if reverse { path.reversed::<SimpleBezierPath>() } else { path }
}

fn emit(case_id: usize, reverse_a: bool, reverse_b: bool, reverse_operands: bool) {
    let a = GraphPath::from_path(&curve(true, reverse_a), 1);
    let b = GraphPath::from_path(&curve(false, reverse_b), 2);
    let graph = if reverse_operands { b.collide(a, 0.01) } else { a.collide(b, 0.01) };
    println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
    println!("case,{case_id},{},{},{}", reverse_a as u8, reverse_b as u8, reverse_operands as u8);
    let refs: Vec<_> = graph.all_edge_refs().collect();
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (c1, c2) = edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                c1.0, c1.1, c2.0, c2.1, edge.kind());
        }
    }
    for (edge_index, edge_ref) in refs.iter().enumerate() {
        let following = graph.following_edge_ref(*edge_ref);
        let next = refs.iter().position(|candidate| *candidate == following).unwrap();
        println!("following,{edge_index},{next}");
    }
}

fn main() {
    let mut case_id = 0;
    for reverse_a in [false, true] {
        for reverse_b in [false, true] {
            for reverse_operands in [false, true] {
                emit(case_id, reverse_a, reverse_b, reverse_operands);
                case_id += 1;
            }
        }
    }
}

use flo_curves::*;
use flo_curves::bezier::path::*;

fn tangent_cubic(upper: bool, reverse: bool) -> SimpleBezierPath {
    let sign = if upper { 1.0 } else { -1.0 };
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, sign * 0.25))
        .curve_to(
            (Coord2(1.0 / 3.0, sign * -1.0 / 12.0), Coord2(2.0 / 3.0, sign * -1.0 / 12.0)),
            Coord2(1.0, sign * 0.25),
        )
        .build();
    if reverse { path.reversed::<SimpleBezierPath>() } else { path }
}

fn emit(case_id: usize, reverse_upper: bool, reverse_lower: bool, reverse_operands: bool) {
    let upper = GraphPath::from_path(&tangent_cubic(true, reverse_upper), 1);
    let lower = GraphPath::from_path(&tangent_cubic(false, reverse_lower), 2);
    let graph = if reverse_operands { lower.collide(upper, 0.01) } else { upper.collide(lower, 0.01) };
    println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
    println!("case,{case_id},{},{},{}", reverse_upper as u8, reverse_lower as u8, reverse_operands as u8);
    let refs: Vec<_> = graph.all_edge_refs().collect();
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (c1,c2)=edge.control_points();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(),edge.end_point_index(),edge.label(),c1.0,c1.1,c2.0,c2.1,edge.kind());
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
    for reverse_upper in [false, true] {
        for reverse_lower in [false, true] {
            for reverse_operands in [false, true] {
                emit(case_id, reverse_upper, reverse_lower, reverse_operands);
                case_id += 1;
            }
        }
    }
}

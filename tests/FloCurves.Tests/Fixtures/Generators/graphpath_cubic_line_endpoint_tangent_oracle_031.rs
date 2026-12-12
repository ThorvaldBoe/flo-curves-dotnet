use flo_curves::*;
use flo_curves::bezier::path::*;

fn cubic(reverse: bool) -> SimpleBezierPath {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(0.0, 1.0))
        .curve_to((Coord2(1.0, 0.0), Coord2(2.0, 0.0)), Coord2(3.0, 1.0))
        .build();
    if reverse { path.reversed::<SimpleBezierPath>() } else { path }
}

fn line(reverse: bool) -> SimpleBezierPath {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-1.0, 0.25))
        .line_to(Coord2(1.5, 0.25)).build();
    if reverse { path.reversed::<SimpleBezierPath>() } else { path }
}

fn emit(case_id: usize, rev_a: bool, rev_b: bool, reverse_operands: bool) {
    let a = GraphPath::from_path(&cubic(rev_a), 1);
    let b = GraphPath::from_path(&line(rev_b), 2);
    let graph = if reverse_operands { b.collide(a, 0.01) } else { a.collide(b, 0.01) };
    println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
    println!("case,{case_id},{},{},{}", rev_a as u8, rev_b as u8, reverse_operands as u8);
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
    let mut case_id=0;
    for rev_a in [false,true] { for rev_b in [false,true] { for reverse_operands in [false,true] {
        emit(case_id,rev_a,rev_b,reverse_operands); case_id += 1;
    }}}
}

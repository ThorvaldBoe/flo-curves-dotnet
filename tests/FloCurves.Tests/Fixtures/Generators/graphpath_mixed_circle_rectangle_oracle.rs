use flo_curves::*;
use flo_curves::arc::Circle;
use flo_curves::bezier::path::*;

const LABELS: [i32; 4] = [11, 22, 33, 44];

fn path(index: usize) -> SimpleBezierPath {
    match index {
        0 => Circle::new(Coord2(-1.0, 0.0), 5.0).to_path::<SimpleBezierPath>(),
        1 => Circle::new(Coord2(2.0, 1.0), 5.0).to_path::<SimpleBezierPath>(),
        2 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-5.0, -4.0))
            .line_to(Coord2(3.0, -4.0)).line_to(Coord2(3.0, 4.0))
            .line_to(Coord2(-5.0, 4.0)).line_to(Coord2(-5.0, -4.0)).build(),
        3 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-2.0, -5.0))
            .line_to(Coord2(6.0, -5.0)).line_to(Coord2(6.0, 3.0))
            .line_to(Coord2(-2.0, 3.0)).line_to(Coord2(-2.0, -5.0)).build(),
        _ => unreachable!(),
    }
}

fn emit(order: &[usize; 4], case_id: usize) {
    let mut graph = GraphPath::from_path(&path(order[0]), LABELS[order[0]]);
    for index in &order[1..] {
        graph = graph.collide(GraphPath::from_path(&path(*index), LABELS[*index]), 0.01);
    }

    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    println!("case,{case_id},{},{},{},{}", LABELS[order[0]], LABELS[order[1]], LABELS[order[2]], LABELS[order[3]]);
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            println!("edge,{point_index},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, edge.kind());
        }
    }

    let edges: Vec<_> = graph.all_edge_refs().collect();
    for (edge_index, edge) in edges.iter().enumerate() {
        let next = graph.following_edge_ref(*edge);
        let following_index = edges.iter().position(|candidate| *candidate == next).unwrap();
        println!("following,{edge_index},{following_index}");
    }
}

fn permute(order: &mut [usize; 4], offset: usize, case_id: &mut usize) {
    if offset == order.len() {
        emit(order, *case_id);
        *case_id += 1;
        return;
    }

    for index in offset..order.len() {
        order.swap(offset, index);
        permute(order, offset + 1, case_id);
        order.swap(offset, index);
    }
}

fn main() {
    let mut order = [0, 1, 2, 3];
    let mut case_id = 0;
    permute(&mut order, 0, &mut case_id);
}

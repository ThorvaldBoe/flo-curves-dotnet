use flo_curves::*;
use flo_curves::arc::Circle;
use flo_curves::bezier::path::*;

const CENTERS: [(f64, f64); 5] = [(-4.0, -1.0), (1.0, 5.0), (6.0, 0.0), (1.0, -6.0), (-5.0, -5.0)];
const RADIUS: f64 = 6.5;
const LABELS: [i32; 5] = [11, 22, 33, 44, 55];

fn circle(index: usize) -> SimpleBezierPath {
    let (x, y) = CENTERS[index];
    Circle::new(Coord2(x, y), RADIUS).to_path::<SimpleBezierPath>()
}

fn emit(order: &[usize; 5], case_id: usize) {
    let mut graph = GraphPath::from_path(&circle(order[0]), LABELS[order[0]]);
    for index in &order[1..] {
        graph = graph.collide(GraphPath::from_path(&circle(*index), LABELS[*index]), 0.01);
    }

    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    println!("case,{case_id},{},{},{},{},{}", LABELS[order[0]], LABELS[order[1]], LABELS[order[2]], LABELS[order[3]], LABELS[order[4]]);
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

    let refs: Vec<_> = graph.all_edge_refs().collect();
    for (edge_index, edge_ref) in refs.iter().enumerate() {
        let next = graph.following_edge_ref(*edge_ref);
        let following_index = refs.iter().position(|candidate| *candidate == next).unwrap();
        println!("following,{edge_index},{following_index}");
    }
}

fn permute(order: &mut [usize; 5], offset: usize, case_id: &mut usize) {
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
    let mut order = [0, 1, 2, 3, 4];
    let mut case_id = 0;
    permute(&mut order, 0, &mut case_id);
}

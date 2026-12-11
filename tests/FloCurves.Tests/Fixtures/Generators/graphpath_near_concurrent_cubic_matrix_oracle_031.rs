use flo_curves::*;
use flo_curves::bezier::path::*;

const LABELS: [i32; 3] = [11, 22, 33];
const DIRECTIONS: [(f64, f64); 3] = [(1.0, 0.0), (-0.5, 0.8660254037844386), (-0.5, -0.8660254037844386)];
const ORDERS: [[usize; 3]; 6] = [[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]];
const OFFSETS: [f64; 9] = [-0.1, -0.01, -0.001, -0.0001, 0.0, 0.0001, 0.001, 0.01, 0.1];

fn curve(index: usize, offset: f64) -> SimpleBezierPath {
    let (ux, uy) = DIRECTIONS[index];
    let nx = -uy; let ny = ux;
    let shift = if index == 2 { offset } else { 0.0 };
    let point = |along: f64, normal: f64| Coord2(along * ux + (normal + shift) * nx, along * uy + (normal + shift) * ny);
    BezierPathBuilder::<SimpleBezierPath>::start(point(-10.0, 0.0))
        .curve_to((point(-3.0, 1.5), point(3.0, -1.5)), point(10.0, 0.0))
        .build()
}

fn main() {
    for (offset_index, offset) in OFFSETS.iter().copied().enumerate() {
      for (order_index, order) in ORDERS.iter().enumerate() {
        let case_id = offset_index * ORDERS.len() + order_index;
        let graph = GraphPath::from_path(&curve(order[0], offset), LABELS[order[0]])
            .collide(GraphPath::from_path(&curve(order[1], offset), LABELS[order[1]]), 0.01)
            .collide(GraphPath::from_path(&curve(order[2], offset), LABELS[order[2]]), 0.01);
        println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
        println!("case,{case_id},{:.17},{},{},{}", offset, LABELS[order[0]], LABELS[order[1]], LABELS[order[2]]);
        for point_index in 0..graph.num_points() {
            let point = graph.point_position(point_index);
            println!("point,{case_id},{point_index},{:.17},{:.17}", point.0, point.1);
            for edge in graph.edges_for_point(point_index) {
                let (control1, control2) = edge.control_points();
                println!("edge,{case_id},{point_index},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}", edge.start_point_index(), edge.end_point_index(), edge.label(), control1.0, control1.1, control2.0, control2.1, edge.kind());
            }
        }
        let refs: Vec<_> = graph.all_edge_refs().collect();
        for (edge_index, edge_ref) in refs.iter().enumerate() {
            let next = graph.following_edge_ref(*edge_ref);
            let following_index = refs.iter().position(|candidate| *candidate == next).unwrap();
            println!("following,{case_id},{edge_index},{following_index}");
        }
      }
    }
}

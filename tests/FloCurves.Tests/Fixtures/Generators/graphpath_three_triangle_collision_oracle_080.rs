use flo_curves::*;
use flo_curves::bezier::path::*;

const V: [(f64, f64); 3] = [(1.0, 0.0), (0.5, 0.8660254037844386), (-0.5, 0.8660254037844386)];
const N: [(f64, f64); 3] = [(0.0, 1.0), (-0.8660254037844386, 0.5), (-0.8660254037844386, -0.5)];
const ORDERS: [[usize; 3]; 6] = [[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]];

fn triangle(index: usize) -> SimpleBezierPath {
    let (vx, vy) = V[index];
    let (nx, ny) = N[index];
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-4.0 * vx, -4.0 * vy))
        .line_to(Coord2(4.0 * vx, 4.0 * vy))
        .line_to(Coord2(4.0 * nx, 4.0 * ny))
        .line_to(Coord2(-4.0 * vx, -4.0 * vy))
        .build()
}

fn main() {
    let selected_case = std::env::args().nth(1).and_then(|value| value.parse::<usize>().ok());
    for (case_id, order) in ORDERS.iter().enumerate() {
        if selected_case.is_some_and(|selected| selected != case_id) { continue; }
        let first = triangle(order[0]);
        let mut graph = GraphPath::from_path(&first, [11,22,33][order[0]])
            .collide(GraphPath::from_path(&triangle(order[1]), [11,22,33][order[1]]), 0.01);
        graph = graph.collide(GraphPath::from_path(&triangle(order[2]), [11,22,33][order[2]]), 0.01);
        println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
        println!("case,{case_id},{},{},{}", [11,22,33][order[0]], [11,22,33][order[1]], [11,22,33][order[2]]);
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
}

use flo_curves::*;
use flo_curves::bezier::path::*;

const LABELS: [i32; 6] = [11, 22, 33, 44, 55, 66];
const DIRECTIONS: [(f64, f64); 6] = [
    (1.0, 0.0),
    (0.42261826174069944, 0.9063077870366499),
    (-0.8660254037844387, 0.5),
    (-0.5735764363510462, -0.8191520442889918),
    (0.5, -0.8660254037844386),
    (0.0, 1.0),
];

fn permutations(prefix: &mut Vec<usize>, remaining: &mut Vec<usize>, output: &mut Vec<Vec<usize>>) {
    if remaining.is_empty() { output.push(prefix.clone()); return; }
    for index in 0..remaining.len() {
        let value = remaining.remove(index);
        prefix.push(value);
        permutations(prefix, remaining, output);
        prefix.pop();
        remaining.insert(index, value);
    }
}

fn curve(index: usize) -> SimpleBezierPath {
    let (ux, uy) = DIRECTIONS[index];
    let nx = -uy; let ny = ux;
    let point = |along: f64, normal: f64| Coord2(along * ux + normal * nx, along * uy + normal * ny);
    BezierPathBuilder::<SimpleBezierPath>::start(point(-10.0, 0.0))
        .curve_to((point(-3.0, 1.5), point(3.0, -1.5)), point(10.0, 0.0))
        .build()
}

fn main() {
    let mut orders = Vec::new();
    permutations(&mut Vec::new(), &mut vec![0, 1, 2, 3, 4, 5], &mut orders);
    for (case_id, order) in orders.iter().enumerate() {
        let graph = GraphPath::from_path(&curve(order[0]), LABELS[order[0]])
            .collide(GraphPath::from_path(&curve(order[1]), LABELS[order[1]]), 0.01)
            .collide(GraphPath::from_path(&curve(order[2]), LABELS[order[2]]), 0.01)
            .collide(GraphPath::from_path(&curve(order[3]), LABELS[order[3]]), 0.01)
            .collide(GraphPath::from_path(&curve(order[4]), LABELS[order[4]]), 0.01)
            .collide(GraphPath::from_path(&curve(order[5]), LABELS[order[5]]), 0.01);
        println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
        println!("case,{case_id},{},{},{},{},{},{}", LABELS[order[0]], LABELS[order[1]], LABELS[order[2]], LABELS[order[3]], LABELS[order[4]], LABELS[order[5]]);
        for point_index in 0..graph.num_points() {
            let point = graph.point_position(point_index);
            println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
            for edge in graph.edges_for_point(point_index) {
                let (control1, control2) = edge.control_points();
                println!("edge,{point_index},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}", edge.start_point_index(), edge.end_point_index(), edge.label(), control1.0, control1.1, control2.0, control2.1, edge.kind());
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

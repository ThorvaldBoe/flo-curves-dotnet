use flo_curves::bezier::path::*;
use flo_curves::{BezierCurve, Coord2};

fn next(state: &mut u64) -> u64 {
    *state ^= *state << 13;
    *state ^= *state >> 7;
    *state ^= *state << 17;
    *state
}

fn offset(state: &mut u64) -> f64 {
    ((next(state) % 301) as i32 - 150) as f64 / 1000.0
}

fn path(start: Coord2, end: Coord2) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(start).line_to(end).build()
}

fn emit(graph: &GraphPath<Coord2, i32>) {
    let edge_refs = graph.all_edge_refs().collect::<Vec<_>>();
    println!("counts,{},{}", graph.num_points(), graph.all_edges().count());
    for point_index in 0..graph.num_points() {
        let point = graph.point_position(point_index);
        println!("point,{point_index},{:.17},{:.17}", point.0, point.1);
        for edge in graph.edges_for_point(point_index) {
            let (control1, control2) = edge.control_points();
            let following_ref = graph.following_edge_ref(GraphEdgeRef::from(&edge));
            let following_slot = edge_refs.iter().position(|candidate| *candidate == following_ref).unwrap();
            println!("edge,{},{},{},{:.17},{:.17},{:.17},{:.17},{}",
                edge.start_point_index(), edge.end_point_index(), edge.label(),
                control1.0, control1.1, control2.0, control2.1, following_slot);
        }
    }
}

fn main() {
    let accuracy = 0.2;
    let mut state = 0x6f30_31a7_0202_2026u64;
    let mut starts = Vec::new();
    for group in 0..32 {
        let count = 4 + (next(&mut state) % 7) as usize;
        let center_x = (group % 8) as f64 * 1.5 - 5.25;
        let center_y = (group / 8) as f64 * 1.5 - 2.25;
        for _ in 0..count {
            starts.push(Coord2(center_x + offset(&mut state), center_y + offset(&mut state)));
        }
    }
    let paths = starts.iter().enumerate().map(|(index, start)| {
        path(*start, Coord2(100.0 + index as f64, -100.0 + index as f64 * 0.75))
    }).collect::<Vec<_>>();
    let labels = (1001..=1000 + paths.len() as i32).collect::<Vec<_>>();
    print!("input,{accuracy},{}", paths.len());
    for ((start, end), label) in paths.iter().map(|path| (path.0, path.1.last().unwrap().2)).zip(labels.iter()) {
        print!(",{:.17},{:.17},{:.17},{:.17},{label}", start.0, start.1, end.0, end.1);
    }
    println!();

    let references = paths.iter().zip(labels.iter().copied()).collect::<Vec<_>>();
    let mut graph = GraphPath::from_merged_paths(references);
    println!("changed,{}", graph.combine_overlapping_points(accuracy));
    emit(&graph);
}

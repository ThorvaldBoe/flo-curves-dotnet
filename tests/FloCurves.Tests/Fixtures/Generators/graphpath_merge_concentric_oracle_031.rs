use flo_curves::bezier::path::*;
use flo_curves::{BezierCurve, Coord2};

fn next(state: &mut u64) -> u64 {
    *state ^= *state << 13;
    *state ^= *state >> 7;
    *state ^= *state << 17;
    *state
}

fn offset(state: &mut u64) -> f64 {
    ((next(state) % 401) as i32 - 200) as f64 / 1000.0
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
    let mut state = 0x031c_0cce_2026_1211u64;
    let mut paths = Vec::new();
    let mut labels = Vec::new();
    let mut input_rows = Vec::new();
    let mut index = 0usize;

    // Five concentric, phase-shifted rings. Radius-dependent spacing gives
    // distinct inner chaining and outer near-neighbor behavior versus grids.
    for ring in 0..5 {
        let radius = 1.15 + ring as f64 * 0.43;
        let phase = ring as f64 * 0.071;
        for station in 0..40 {
            let angle = std::f64::consts::TAU * station as f64 / 40.0 + phase;
            let center_x = radius * angle.cos();
            let center_y = radius * angle.sin();
            let count = 4 + (next(&mut state) % 7) as usize;
            for _ in 0..count {
                let start = Coord2(center_x + offset(&mut state), center_y + offset(&mut state));
                let end = Coord2(2000.0 + index as f64, -3000.0 + index as f64 * 0.375);
                let label = 5001 + index as i32;
                input_rows.push(format!("{:.17},{:.17},{:.17},{:.17},{label}", start.0, start.1, end.0, end.1));
                paths.push(path(start, end));
                labels.push(label);
                index += 1;
            }
        }
    }

    print!("input,{accuracy},{}", paths.len());
    for row in input_rows { print!(",{row}"); }
    println!();
    let references = paths.iter().zip(labels).collect::<Vec<_>>();
    let mut graph = GraphPath::from_merged_paths(references);
    println!("changed,{}", graph.combine_overlapping_points(accuracy));
    emit(&graph);
}

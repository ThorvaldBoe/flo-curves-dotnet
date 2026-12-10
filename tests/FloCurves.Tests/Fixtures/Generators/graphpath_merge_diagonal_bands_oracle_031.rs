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
    let mut state = 0x031d_1a9e_2026_1210u64;
    let mut paths = Vec::new();
    let mut labels = Vec::new();
    let mut input_rows = Vec::new();
    let mut index = 0usize;

    // Six diagonal bands, each with 24 near-neighbor centers. Adjacent bands
    // alternate their vertical phase to produce a staggered lattice.
    for band in 0..6 {
        let base_x = if band % 2 == 0 { -12.0 } else { 12.0 };
        let base_y = (band as f64 - 2.5) * 3.0;
        for station in 0..24 {
            let phase = if station % 2 == 0 { -0.11 } else { 0.11 };
            let center_x = base_x + station as f64 * 0.31;
            let center_y = base_y + station as f64 * 0.19 + phase;
            let count = 4 + (next(&mut state) % 7) as usize;
            for _ in 0..count {
                let start = Coord2(center_x + offset(&mut state), center_y + offset(&mut state));
                let end = Coord2(1000.0 + index as f64, -1500.0 + index as f64 * 0.625);
                let label = 3001 + index as i32;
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
use flo_curves::*;
use flo_curves::bezier::path::*;
use std::env;
use std::fs;

fn build_loop(values: &[f64], offset: usize) -> SimpleBezierPath {
    let mut builder = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(values[offset], values[offset + 1]));
    for segment in 0..6 {
        let index = offset + 2 + segment * 6;
        builder = builder.curve_to(
            (Coord2(values[index], values[index + 1]), Coord2(values[index + 2], values[index + 3])),
            Coord2(values[index + 4], values[index + 5]),
        );
    }
    builder.build()
}

fn main() {
    let input_path = env::args().nth(1).expect("input fixture path required");
    let input = fs::read_to_string(input_path).expect("failed to read input fixture");
    let mut case_count = 0;

    for line in input.lines().filter(|line| line.starts_with("case,")) {
        let fields: Vec<_> = line.split(',').collect();
        assert_eq!(fields.len(), 80);
        let case_id: usize = fields[1].parse().unwrap();
        let values: Vec<f64> = fields[4..].iter().map(|value| value.parse().unwrap()).collect();
        assert_eq!(values.len(), 76);
        let mut first = build_loop(&values, 0);
        let mut second = build_loop(&values, 38);
        if fields[2] == "1" {
            first = first.reversed::<SimpleBezierPath>();
        }
        if fields[3] == "1" {
            second = second.reversed::<SimpleBezierPath>();
        }

        let graph = GraphPath::from_path(&second, 2)
            .collide(GraphPath::from_path(&first, 1), 0.01);
        println!("{line}");
        println!("counts,{case_id},{},{}", graph.num_points(), graph.all_edges().count());
        for point_index in 0..graph.num_points() {
            let point = graph.point_position(point_index);
            println!("point,{case_id},{point_index},{:.17},{:.17}", point.0, point.1);
            for edge in graph.edges_for_point(point_index) {
                let (control1, control2) = edge.control_points();
                println!("edge,{case_id},{},{},{},{:.17},{:.17},{:.17},{:.17},{:?}",
                    edge.start_point_index(), edge.end_point_index(), edge.label(),
                    control1.0, control1.1, control2.0, control2.1, edge.kind());
            }
        }

        let edge_refs: Vec<_> = graph.all_edge_refs().collect();
        for (edge_index, edge_ref) in edge_refs.iter().enumerate() {
            let following = graph.following_edge_ref(*edge_ref);
            let following_index = edge_refs.iter().position(|candidate| *candidate == following);
            match following_index {
                Some(index) => println!("following,{case_id},{edge_index},{index}"),
                None => println!("following,{case_id},{edge_index},none"),
            }
        }
        case_count += 1;
    }

    assert_eq!(case_count, 240);
}

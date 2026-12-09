use flo_curves::bezier::path::*;
use flo_curves::*;

fn rectangle(left: f64, top: f64, right: f64, bottom: f64) -> SimpleBezierPath {
    BezierPathBuilder::<SimpleBezierPath>::start(Coord2(left, top))
        .line_to(Coord2(right, top))
        .line_to(Coord2(right, bottom))
        .line_to(Coord2(left, bottom))
        .line_to(Coord2(left, top))
        .build()
}

fn dump_paths(operation: &str, variant: &str, group: &str, paths: &[SimpleBezierPath]) {
    println!("paths,{operation},{variant},{group},{}", paths.len());
    for (path_index, (path_start, segments)) in paths.iter().enumerate() {
        println!("path,{operation},{variant},{group},{path_index},{:.17},{:.17},{}",
            path_start.0, path_start.1, segments.len());
        let mut start = *path_start;
        for (segment_index, (control1, control2, end)) in segments.iter().enumerate() {
            println!("segment,{operation},{variant},{group},{path_index},{segment_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                start.0, start.1, control1.0, control1.1, control2.0, control2.1, end.0, end.1);
            start = *end;
        }
    }
}

fn main() {
    // Baseline, operand swap, reversed winding, and reversed winding plus operand swap.
    for (variant, swap_operands, reverse_winding) in [
        ("forward", false, false),
        ("swapped", true, false),
        ("reversed", false, true),
        ("reversed_swapped", true, true),
    ] {
        let mut outer = rectangle(0.0, 0.0, 10.0, 10.0);
        let mut inner = rectangle(3.0, 3.0, 7.0, 7.0).reversed::<SimpleBezierPath>();
        let mut crossbar = rectangle(-1.0, 4.0, 11.0, 6.0);
        if reverse_winding {
            outer = outer.reversed::<SimpleBezierPath>();
            inner = inner.reversed::<SimpleBezierPath>();
            crossbar = crossbar.reversed::<SimpleBezierPath>();
        }
        let ring = vec![outer, inner];
        let bar = vec![crossbar];
        let (first, second) = if swap_operands { (&bar, &ring) } else { (&ring, &bar) };

        let added = path_add::<SimpleBezierPath>(first, second, 0.01);
        dump_paths("add", variant, "R", &added);
        let intersected = path_intersect::<SimpleBezierPath>(first, second, 0.01);
        dump_paths("intersect", variant, "R", &intersected);
        let subtracted = path_sub::<SimpleBezierPath>(first, second, 0.01);
        dump_paths("subtract", variant, "R", &subtracted);

        let full = path_full_intersect::<SimpleBezierPath>(first, second, 0.01);
        dump_paths("full_intersect", variant, "I", &full.intersecting_path);
        dump_paths("full_intersect", variant, "A", &full.exterior_paths[0]);
        dump_paths("full_intersect", variant, "B", &full.exterior_paths[1]);
    }
}

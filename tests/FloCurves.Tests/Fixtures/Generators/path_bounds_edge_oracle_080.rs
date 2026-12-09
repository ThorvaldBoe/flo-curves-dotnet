use flo_curves::*;
use flo_curves::bezier::path::*;

fn build_case(id: usize) -> SimpleBezierPath {
    match id {
        0 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-2.0, 3.0))
            .curve_to((Coord2(7.0, -9.0), Coord2(-5.0, 8.0)), Coord2(4.0, -1.0)).build(),
        1 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-3.0, 2.0))
            .curve_to((Coord2(-1.0, 2.0), Coord2(1.0, 2.0)), Coord2(3.0, 2.0)).build(),
        2 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-10.0, 4.0)).build(),
        3 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-8.0, -4.0))
            .curve_to((Coord2(-6.0, -10.0), Coord2(-3.0, 7.0)), Coord2(-1.0, 1.0))
            .curve_to((Coord2(2.0, -8.0), Coord2(5.0, 9.0)), Coord2(8.0, 2.0)).build(),
        4 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1_000_006.0, -1_999_988.0))
            .curve_to((Coord2(999_979.0, -2_000_036.0), Coord2(1_000_015.0, -1_999_968.0)),
                      Coord2(999_988.0, -2_000_004.0)).build(),
        5 => build_case(0).reversed(),
        6 => BezierPathBuilder::<SimpleBezierPath>::start(Coord2(-10.0, 4.0))
            .curve_to((Coord2(-10.0, 4.0), Coord2(-10.0, 4.0)), Coord2(-10.0, 4.0)).build(),
        _ => panic!("unknown case"),
    }
}

fn main() {
    for id in 0..7 {
        let path = build_case(id);
        let exact: Bounds<Coord2> = path_bounding_box(&path);
        let fast: Bounds<Coord2> = path_fast_bounding_box(&path);
        println!("case,{id},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
            exact.min().0, exact.min().1, exact.max().0, exact.max().1,
            fast.min().0, fast.min().1, fast.max().0, fast.max().1);
    }
}

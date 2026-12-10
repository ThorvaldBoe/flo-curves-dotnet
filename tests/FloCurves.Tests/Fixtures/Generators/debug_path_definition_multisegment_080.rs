use flo_curves::bezier::path::{BezierPathBuilder, SimpleBezierPath};
use flo_curves::debug::bezier_path_to_rust_definition;
use flo_curves::Coord2;

fn main() {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(1.0, 2.0))
        .curve_to((Coord2(3.0, 4.0), Coord2(5.0, 6.0)), Coord2(7.0, 8.0))
        .curve_to((Coord2(9.0, 10.0), Coord2(11.0, 12.0)), Coord2(13.0, 14.0))
        .build();
    println!("{}", bezier_path_to_rust_definition(&path));
}
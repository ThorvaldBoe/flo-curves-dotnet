use flo_curves::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

fn main() {
    let path: SimpleBezierPath = BezierPathBuilder::start(Coord2(2.0, 2.0))
        .line_to(Coord2(8.0, 2.0))
        .line_to(Coord2(8.0, 8.0))
        .line_to(Coord2(2.0, 8.0))
        .line_to(Coord2(2.0, 2.0))
        .build();
    let contour = PathContour::from_path(vec![path], ContourSize(12, 12));
    println!("x,y,inside");
    for &y in &[1, 2, 3, 5, 7, 8, 9] {
        for &x in &[1, 2, 3, 7, 8, 9] {
            println!("{},{},{}", x, y, contour_point_is_inside(&contour, ContourPosition(x, y)));
        }
    }
}
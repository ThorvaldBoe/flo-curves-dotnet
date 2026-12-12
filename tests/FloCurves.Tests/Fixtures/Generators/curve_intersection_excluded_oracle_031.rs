use flo_curves::bezier::{curve_intersects_curve_clip, Curve};
use flo_curves::{BezierCurve, BezierCurveFactory};
use flo_curves::geo::Coord2;
use flo_curves::line::line_to_bezier;

fn emit(name: &str, first: &Curve<Coord2>, second: &Curve<Coord2>, accuracy: f64) {
    let intersections = curve_intersects_curve_clip(first, second, accuracy);
    println!("case,{name},{}", intersections.len());
    for (index, (first_t, second_t)) in intersections.iter().enumerate() {
        let first_point = first.point_at_pos(*first_t);
        let second_point = second.point_at_pos(*second_t);
        let dx = first_point.0 - second_point.0;
        let dy = first_point.1 - second_point.1;
        let distance = (dx * dx + dy * dy).sqrt();
        println!("hit,{name},{index},{first_t:.17e},{second_t:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{distance:.17e}",
            first_point.0, first_point.1, second_point.0, second_point.1);
    }
}

fn main() {
    let line_1 = line_to_bezier::<_, Curve<Coord2>>(&(Coord2(1.0, 5.0), Coord2(3.0, 3.0)));
    let line_2 = line_to_bezier::<_, Curve<Coord2>>(&(Coord2(5.0, 1.0), Coord2(3.0, 3.0)));
    emit("todo_line", &line_1, &line_2, 0.1);
    emit("todo_line_reversed", &line_2, &line_1, 0.1);

    let near_1 = Curve::<Coord2>::from_points(Coord2(304.6919250488281, 880.6288452148438), (Coord2(304.2330017089844, 879.1104736328125), Coord2(301.8935546875, 878.1200561523438)), Coord2(296.8869323730469, 873.9132690429688));
    let near_2 = Curve::<Coord2>::from_points(Coord2(301.61907958984375, 877.5440673828125), (Coord2(300.2510986328125, 876.6381225585938), Coord2(298.3997802734375, 875.2341918945313)), Coord2(296.0204772949219, 873.1698608398438));
    emit("nearby_3", &near_1, &near_2, 0.01);
    emit("nearby_3_reversed", &near_2, &near_1, 0.01);
}

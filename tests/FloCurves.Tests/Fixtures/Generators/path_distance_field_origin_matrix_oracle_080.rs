use flo_curves::Coord2;
use flo_curves::bezier::path::{BezierPathBuilder, SimpleBezierPath};
use flo_curves::bezier::rasterize::MarchingParabolaDistanceField;
use flo_curves::bezier::vectorize::{ContourPosition, SampledSignedDistanceField};

fn main() {
    let path = BezierPathBuilder::<SimpleBezierPath>::start(Coord2(15.0, 20.0))
        .line_to(Coord2(35.0, 20.0))
        .line_to(Coord2(35.0, 40.0))
        .line_to(Coord2(15.0, 40.0))
        .line_to(Coord2(15.0, 20.0))
        .build();
    let samples = [(0, 0), (5, 15), (10, 20), (20, 15), (20, 25), (30, 30), (50, 50), (63, 63)];
    let cases = [(0.0, 0.0), (5.0, 15.0), (15.0, 5.0)];

    for (case_index, (x_origin, y_origin)) in cases.iter().enumerate() {
        let field = MarchingParabolaDistanceField::from_path_region(
            *x_origin, *y_origin, 64, 64, vec![path.clone()],
        );
        for (x, y) in samples {
            println!("{case_index},{x},{y},{:.17e}",
                field.distance_at_point(ContourPosition(x, y)));
        }
    }
}

use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;
use flo_curves::bezier::{curve_intersects_curve_clip, Curve};

fn curve(start: (f64, f64), control1: (f64, f64), control2: (f64, f64), end: (f64, f64)) -> Curve<Coord2> {
    Curve::from_points(
        Coord2(start.0, start.1),
        (Coord2(control1.0, control1.1), Coord2(control2.0, control2.1)),
        Coord2(end.0, end.1),
    )
}

fn main() {
    let diagonal1 = curve(
        (522.6328510802869, 613.7830260553299),
        (516.1288877500185, 581.0853943497335),
        (509.6251664511383, 548.3889794180926),
        (503.12144515225805, 515.6925644864517),
    );
    let diagonal2 = curve(
        (503.12144515225805, 515.6925644864517),
        (521.5936893465483, 608.5588072325999),
        (540.0603929756934, 701.3971956767845),
        (558.5270966048384, 794.2355841209692),
    );
    let vertical1 = curve(
        (384.0, 352.0), (384.0, 394.68), (384.0, 437.34), (384.0, 480.0),
    );
    let vertical2 = curve(
        (384.0, 496.0), (384.0, 450.66), (384.0, 421.33), (384.0, 392.0),
    );
    let vertical_same_direction = curve(
        (384.0, 392.0), (384.0, 421.33), (384.0, 450.66), (384.0, 496.0),
    );
    let vertical_overlap_reverse = curve(
        (384.0, 460.0), (384.0, 450.66), (384.0, 421.33), (384.0, 392.0),
    );

    let cases = [
        (&diagonal1, &diagonal2),
        (&diagonal2, &diagonal1),
        (&vertical1, &vertical2),
        (&vertical2, &vertical1),
        (&vertical_same_direction, &vertical1),
        (&vertical_overlap_reverse, &vertical1),
    ];

    for (case_index, (first, second)) in cases.into_iter().enumerate() {
        let hits = curve_intersects_curve_clip::<Curve<Coord2>>(first, second, 0.01);
        for (hit_index, (first_t, second_t)) in hits.into_iter().enumerate() {
            println!("{case_index},{hit_index},{first_t:.17e},{second_t:.17e}");
        }
    }
}

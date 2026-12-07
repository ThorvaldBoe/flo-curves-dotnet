use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;
use flo_curves::bezier::{curve_intersects_curve_clip, Curve};

fn curve(points: [(f64, f64); 4]) -> Curve<Coord2> {
    Curve::from_points(Coord2(points[0].0, points[0].1), (Coord2(points[1].0, points[1].1), Coord2(points[2].0, points[2].1)), Coord2(points[3].0, points[3].1))
}

fn main() {
    let cases: [([(f64, f64); 4], [(f64, f64); 4]); 4] = [
        ([(10.0,100.0),(90.0,30.0),(40.0,140.0),(220.0,220.0)], [(67.25,113.48),(146.18,85.98),(109.35,211.01),(181.38,199.44)]),
        ([(67.25,113.48),(155.03,82.90),(99.65,240.93),(210.0,190.0)], [(77.5,103.75),(97.5,132.5),(130.0,180.0),(220.0,220.0)]),
        ([(80.317,107.796),(82.851,111.424),(85.591,115.301),(88.615,119.383)], [(81.248,109.971),(118.038,104.934),(122.245,142.970),(134.936,171.219)]),
        ([(81.248,109.971),(118.038,104.934),(122.245,142.970),(134.936,171.219)], [(80.317,107.796),(82.851,111.424),(85.591,115.301),(88.615,119.383)]),
    ];
    for (index, (a, b)) in cases.iter().enumerate() {
        let first = curve(*a);
        let second = curve(*b);
        let hits = curve_intersects_curve_clip(&first, &second, 0.01);
        print!("{}", index + 1);
        for (ta, tb) in hits { print!(",{:.17e},{:.17e}", ta, tb); }
        println!();
    }
}

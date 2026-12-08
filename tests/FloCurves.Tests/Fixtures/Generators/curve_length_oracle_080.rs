use flo_curves::bezier::*;
use flo_curves::Coord2;

fn main() {
    let cases = [
        Curve::from_points(Coord2(412.0, 500.0), (Coord2(412.0, 500.0), Coord2(412.0, 500.0)), Coord2(412.0, 500.0)),
        Curve::from_points(Coord2(412.0, 500.0), (Coord2(412.0, 500.0), Coord2(163.0, 504.0)), Coord2(308.0, 665.0)),
        Curve::from_points(Coord2(987.7637, 993.9645), (Coord2(991.1699, 994.0231), Coord2(1043.5605, 853.44885)), Coord2(1064.9473, 994.277)),
        Curve::from_points(Coord2(170.83203, 534.28906), (Coord2(140.99219, 492.1289), Coord2(0.52734375, 478.67188)), Coord2(262.95313, 533.2656)),
        Curve::from_points(Coord2(170.83203, 534.28906), (Coord2(35.15625, 502.65625), Coord2(0.52734375, 478.67188)), Coord2(262.95313, 533.2656)),
    ];

    for (case_id, curve) in cases.iter().enumerate() {
        let by_adaptive = curve_length(curve, 0.5);
        let by_subdivision = walk_curve_unevenly(curve, 1000)
            .map(|section| chord_length(&section))
            .sum::<f64>();
        println!("case,{case_id},{by_adaptive:.17},{by_subdivision:.17}");
    }
}

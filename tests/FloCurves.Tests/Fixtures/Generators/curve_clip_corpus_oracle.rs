use flo_curves::BezierCurveFactory;
use flo_curves::Coord2;
use flo_curves::bezier::{curve_intersects_curve_clip, Curve};
use std::fs;

fn main() {
    let input = fs::read_to_string("clip-inputs.csv").unwrap();
    for line in input.lines() {
        let mut fields = line.split(',');
        let id = fields.next().unwrap();
        let values: Vec<f64> = fields.map(|field| field.parse().unwrap()).collect();
        assert_eq!(values.len(), 16);
        let first = Curve::from_points(Coord2(values[0], values[1]), (Coord2(values[2], values[3]), Coord2(values[4], values[5])), Coord2(values[6], values[7]));
        let second = Curve::from_points(Coord2(values[8], values[9]), (Coord2(values[10], values[11]), Coord2(values[12], values[13])), Coord2(values[14], values[15]));
        let forward = curve_intersects_curve_clip(&first, &second, 0.01);
        print!("{id},F,{}", forward.len());
        for (ta, tb) in forward { print!(",{:.17e},{:.17e}", ta, tb); }
        println!();
        let reverse = curve_intersects_curve_clip(&second, &first, 0.01);
        print!("{id},R,{}", reverse.len());
        for (ta, tb) in reverse { print!(",{:.17e},{:.17e}", ta, tb); }
        println!();
    }
}

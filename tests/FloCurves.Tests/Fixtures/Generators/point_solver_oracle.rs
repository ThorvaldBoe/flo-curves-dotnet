use flo_curves::bezier::{BezierCurve, BezierCurveFactory, Curve};
use flo_curves::geo::Coord2;

struct Rng(u64);
impl Rng {
    fn next(&mut self) -> u64 {
        let mut x = self.0;
        x ^= x << 13;
        x ^= x >> 7;
        x ^= x << 17;
        self.0 = x;
        x
    }
    fn unit(&mut self) -> f64 { ((self.next() >> 11) as f64) / ((1u64 << 53) as f64) }
    fn signed(&mut self) -> f64 { self.unit() * 2.0 - 1.0 }
}

fn fmt(v: f64) -> String { format!("{v:.17e}") }
fn main() {
    let case_count = std::env::args().nth(1).and_then(|value| value.parse::<usize>().ok()).unwrap_or(512);
    let scales = [1.0e-8, 1.0e-4, 1.0, 1.0e4, 1.0e8, 1.0e12, 1.0e16, 1.0e20];
    let offsets = [0.0, 1.0, -1.0, 1.0e8, -1.0e8, 1.0e15, -1.0e15];
    let mut rng = Rng(0xA5A5_1D3B_7C9E_2468);
    println!("case,mode,start_x,start_y,c1_x,c1_y,c2_x,c2_y,end_x,end_y,target_x,target_y,rust_t");
    for i in 0..case_count {
        let mode = i % 4;
        let scale = scales[(i / 4) % scales.len()];
        let offset_x = offsets[(i / 32) % offsets.len()];
        let offset_y = -0.37 * offset_x;
        let point = |r: &mut Rng| Coord2(offset_x + r.signed() * scale, offset_y + r.signed() * scale);
        let start = point(&mut rng);
        let c1 = point(&mut rng);
        let c2 = point(&mut rng);
        let end = point(&mut rng);
        let curve: Curve<Coord2> = Curve::from_points(start, (c1, c2), end);
        let t = match mode {
            0 | 1 | 2 => 0.001 + rng.unit() * 0.998,
            _ => if (i / 4) % 2 == 0 { 1.0e-7 } else { 1.0 - 1.0e-7 },
        };
        let mut target = curve.point_at_pos(t);
        if mode == 1 { target.1 += 2.0e-2; }
        if mode == 2 { target.1 += 1.0e-1; }
        let solved = curve.t_for_point(&target);
        let result = solved.map(fmt).unwrap_or_else(|| "none".to_string());
        println!("{i},{mode},{},{},{},{},{},{},{},{},{},{},{}",
            fmt(start.0), fmt(start.1), fmt(c1.0), fmt(c1.1), fmt(c2.0), fmt(c2.1),
            fmt(end.0), fmt(end.1), fmt(target.0), fmt(target.1), result);
    }
}

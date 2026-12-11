use flo_curves::bezier::roots::find_bezier_roots;
use flo_curves::geo::Coord2;
use std::convert::TryInto;

struct Random(u64);
impl Random {
    fn next(&mut self) -> u64 { let mut v=self.0; v^=v<<13; v^=v>>7; v^=v<<17; self.0=v; v }
    fn unit(&mut self) -> f64 { (self.next() >> 11) as f64 / ((1u64 << 53) as f64) }
}
fn roots<const N: usize>(values: &[f64]) -> Vec<f64> {
    let y: [f64; N] = values.try_into().unwrap();
    let controls = std::array::from_fn(|i| Coord2(i as f64 / (N-1) as f64, y[i]));
    find_bezier_roots::<Coord2, N>(controls).into_iter().collect()
}
fn roots_for(values: &[f64]) -> Vec<f64> {
    match values.len() {
        26 => roots::<26>(values), 27 => roots::<27>(values), 28 => roots::<28>(values),
        29 => roots::<29>(values), 30 => roots::<30>(values), 31 => roots::<31>(values),
        32 => roots::<32>(values), 33 => roots::<33>(values), 34 => roots::<34>(values),
        35 => roots::<35>(values), 36 => roots::<36>(values), _ => panic!("bad count")
    }
}
fn main() {
    let case: usize = std::env::args().nth(1).expect("case index").parse().unwrap();
    let counts = [26usize,29,32,35,27,36,30,33,28,34,31,36];
    let scales = [1e-8,1e-3,1.0,1e3,1e8,1e-6,1e6,1.0,1e-2,1e2,1e-4,1.0];
    let biases = [0.0,0.23,-0.31,0.0,0.41,-0.17,0.0,0.29,-0.37,0.13,0.0,-0.23];
    assert!(case < counts.len());
    let mut rng = Random(0xF10C_0020_2600_0001 ^ (case as u64).wrapping_mul(0x9E37_79B9_7F4A_7C15));
    let values = (0..counts[case]).map(|_| ((2.0*rng.unit()-1.0)+biases[case])*scales[case]).collect::<Vec<_>>();
    let found = roots_for(&values);
    let encoded_values = values.iter().map(|v| format!("{v:.17e}")).collect::<Vec<_>>().join(";");
    let encoded_roots = found.iter().map(|v| format!("{v:.17e}")).collect::<Vec<_>>().join(";");
    println!("case{case},{},{encoded_values},{encoded_roots}", values.len());
}

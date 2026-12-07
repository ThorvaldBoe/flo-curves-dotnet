use roots06::{find_roots_cubic as cubic06, find_roots_quadratic as quadratic06, Roots as Roots06};
use roots08::{find_roots_cubic as cubic08, find_roots_quadratic as quadratic08, Roots as Roots08};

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
    fn root(&mut self) -> f64 { self.signed() * 8.0 }
}

fn vals06(roots: Roots06<f64>) -> Vec<f64> {
    match roots { Roots06::No(_) => vec![], Roots06::One([a]) => vec![a], Roots06::Two([a,b]) => vec![a,b], Roots06::Three([a,b,c]) => vec![a,b,c], Roots06::Four([a,b,c,d]) => vec![a,b,c,d] }
}
fn vals08(roots: Roots08<f64>) -> Vec<f64> {
    match roots { Roots08::No(_) => vec![], Roots08::One([a]) => vec![a], Roots08::Two([a,b]) => vec![a,b], Roots08::Three([a,b,c]) => vec![a,b,c], Roots08::Four([a,b,c,d]) => vec![a,b,c,d] }
}
fn fmt(v: f64) -> String { format!("{v:.17e}") }
fn output(values: Vec<f64>) -> String {
    let mut values = values;
    values.sort_by(|a,b| a.total_cmp(b));
    if values.is_empty() { "none".to_string() } else { values.into_iter().map(fmt).collect::<Vec<_>>().join(";") }
}
fn pow10(exponent: i32) -> f64 { 10f64.powi(exponent) }

fn main() {
    println!("id,kind,a,b,c,d,roots006,roots008");
    let mut rng = Rng(0x6A09_E667_F3BC_C909);
    let quad_scales = [-100, -50, -10, 0, 10, 50, 100];
    for i in 0..512usize {
        let family = i % 4;
        let scale = pow10(quad_scales[(i / 4) % quad_scales.len()]);
        let (a,b,c) = match family {
            0 => { let r1=rng.root(); let r2=rng.root(); (scale, -scale*(r1+r2), scale*r1*r2) },
            1 => (scale*rng.signed(), scale*rng.signed(), scale*rng.signed()),
            2 => { let r1=rng.root(); let delta=if i % 8 == 2 { 0.0 } else { pow10(-8) }; let r2=r1+delta; (scale, -scale*(r1+r2), scale*r1*r2) },
            _ => { let b=scale*rng.signed(); let c=scale*rng.signed(); (0.0,b,c) },
        };
        let roots_a=output(vals06(quadratic06(a,b,c)));
        let roots_b=output(vals08(quadratic08(a,b,c)));
        println!("{i},q,{},{},{},{},{},{}",fmt(a),fmt(b),fmt(c),fmt(0.0),roots_a,roots_b);
    }
    let cubic_scales = [-30, -20, -10, 0, 10, 20, 30];
    for i in 0..512usize {
        let id=512+i;
        let family=i%6;
        let scale=pow10(cubic_scales[(i/6)%cubic_scales.len()]);
        let (a,b,c,d)=match family {
            0 | 2 => {
                let r1=rng.root(); let r2=if family==2 {r1} else {rng.root()}; let r3=rng.root();
                (scale, -scale*(r1+r2+r3), scale*(r1*r2+r1*r3+r2*r3), -scale*r1*r2*r3)
            },
            1 => {
                let r=rng.root(); let u=rng.root(); let v=0.25+rng.unit()*4.0;
                (scale, -scale*(r+2.0*u), scale*(2.0*r*u+u*u+v*v), -scale*r*(u*u+v*v))
            },
            3 => (scale, 0.0, scale*rng.signed()*8.0, scale*rng.signed()*16.0),
            4 => (1.0, rng.signed()*8.0, rng.signed()*16.0, rng.signed()*32.0),
            _ => (scale*rng.signed(), scale*rng.signed(), scale*rng.signed(), scale*rng.signed()),
        };
        let roots_a=output(vals06(cubic06(a,b,c,d)));
        let roots_b=output(vals08(cubic08(a,b,c,d)));
        println!("{id},c,{},{},{},{},{},{}",fmt(a),fmt(b),fmt(c),fmt(d),roots_a,roots_b);
    }
}

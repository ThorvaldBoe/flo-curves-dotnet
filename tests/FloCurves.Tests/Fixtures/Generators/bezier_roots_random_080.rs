use flo_curves::bezier::roots::find_bezier_roots;
use flo_curves::geo::Coord2;
use std::convert::TryInto;
use std::io::{self, Write};

struct Random(u64);

impl Random {
    fn next(&mut self) -> u64 {
        let mut value = self.0;
        value ^= value << 13;
        value ^= value >> 7;
        value ^= value << 17;
        self.0 = value;
        value
    }

    fn unit(&mut self) -> f64 {
        (self.next() >> 11) as f64 / ((1u64 << 53) as f64)
    }
}

fn roots<const N: usize>(values: &[f64]) -> Vec<f64> {
    let y: [f64; N] = values.try_into().unwrap();
    let controls = std::array::from_fn(|index| Coord2(index as f64 / (N - 1) as f64, y[index]));
    find_bezier_roots::<Coord2, N>(controls).into_iter().collect()
}

fn roots_for(values: &[f64]) -> Vec<f64> {
    match values.len() {
        2 => roots::<2>(values),
        3 => roots::<3>(values),
        4 => roots::<4>(values),
        5 => roots::<5>(values),
        6 => roots::<6>(values),
        7 => roots::<7>(values),
        8 => roots::<8>(values),
        9 => roots::<9>(values),
        10 => roots::<10>(values),
        11 => roots::<11>(values),
        12 => roots::<12>(values),
        13 => roots::<13>(values),
        14 => roots::<14>(values),
        15 => roots::<15>(values),
        16 => roots::<16>(values),
        17 => roots::<17>(values),
        18 => roots::<18>(values),
        19 => roots::<19>(values),
        20 => roots::<20>(values),
        21 => roots::<21>(values),
        22 => roots::<22>(values),
        23 => roots::<23>(values),
        24 => roots::<24>(values),
        25 => roots::<25>(values),
        _ => panic!("unsupported control count"),
    }
}

fn write_case(index: usize, values: &[f64]) {
    let found = roots_for(values);
    let encoded_values = values.iter().map(|value| format!("{value:.17e}")).collect::<Vec<_>>().join(";");
    let encoded_roots = found.iter().map(|value| format!("{value:.17e}")).collect::<Vec<_>>().join(";");
    println!("case{index},{},{encoded_values},{encoded_roots}", values.len());
    io::stdout().flush().unwrap();
}

fn main() {
    println!("case_id,control_count,control_y,roots");
    let fixed: [&[f64]; 4] = [
        &[-1.0, 1.0],
        &[1.0, -0.7, 0.4, -1.2],
        &[-1.0, -0.25, -2.0, -1.5],
        &[0.25, -0.75, 0.5, -1.0, 0.75, -0.25],
    ];
    for (index, values) in fixed.iter().enumerate() {
        write_case(index, values);
    }

    let mut random = Random(0xF10C_0A55_2026_1209);
    let scales = [1.0e-6, 1.0, 1.0e6];
    let extended_scales = [1.0e-8, 1.0e-6, 1.0, 1.0e6, 1.0e8];
    for index in fixed.len()..2048 {
        let count = if index < 512 {
            2 + (random.next() as usize % 11)
        } else {
            2 + (random.next() as usize % 16)
        };
        let scale = if index < 512 {
            scales[(index - fixed.len()) % scales.len()]
        } else {
            extended_scales[(index - 512) % extended_scales.len()]
        };
        let values = (0..count).map(|_| (2.0 * random.unit() - 1.0) * scale).collect::<Vec<_>>();
        write_case(index, &values);
    }

    // Retain the existing 2,048-row prefix and add a separate high-degree slice.
    // Random controls use degrees 17–24 with the same deterministic RNG stream.
    for index in 2048..2560 {
        let count = 18 + (random.next() as usize % 8);
        let scale = extended_scales[(index - 2048) % extended_scales.len()];
        let values = (0..count).map(|_| (2.0 * random.unit() - 1.0) * scale).collect::<Vec<_>>();
        write_case(index, &values);
    }
}

use flo_curves::bezier::de_casteljau_n;
use flo_curves::{Coord2, Coordinate2D};
use smallvec::SmallVec;

fn points(count: usize) -> SmallVec<[Coord2; 8]> {
    SmallVec::from_vec((0..count).map(|index| {
        let i = index as f64;
        let y_sign = if index % 2 == 0 { 1.0 } else { -1.0 };
        Coord2(0.75 * (i * i - 2.0 * i + 1.5), y_sign * 0.5 * (i + 1.0) + 0.13 * i)
    }).collect())
}

fn main() {
    println!("case,count,t,x,y");
    for (case, count) in [1usize, 2, 4, 7, 9].iter().copied().enumerate() {
        for t in [0.0, 0.125, 0.5, 0.875, 1.0] {
            let point = de_casteljau_n::<Coord2, 8>(t, points(count));
            println!("{case},{count},{t:.17},{:.17},{:.17}", point.x(), point.y());
        }
    }
}

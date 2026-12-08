use flo_curves::geo::*;
use rand::prelude::*;
use std::cmp::Ordering;

const BOUNDS_PER_SET: usize = 512;

fn main() {
    let mut rng = StdRng::from_seed([
        0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15,
        16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31,
    ]);
    let source = random_bounds(&mut rng);
    let target = random_bounds(&mut rng);
    let collisions = sweep_against(source.iter(), target.iter()).collect::<Vec<_>>();

    println!("source_count,{}", source.len());
    println!("target_count,{}", target.len());
    println!("expected_count,{}", collisions.len());
    for (index, bounds) in source.iter().enumerate() {
        write_bounds("source", index, bounds);
    }
    for (index, bounds) in target.iter().enumerate() {
        write_bounds("target", index, bounds);
    }
    for (first, second) in collisions {
        let source_index = source.iter().position(|item| std::ptr::eq(item, first)).unwrap();
        let target_index = target.iter().position(|item| std::ptr::eq(item, second)).unwrap();
        println!("pair,{source_index},{target_index}");
    }
}

fn random_bounds(rng: &mut StdRng) -> Vec<Bounds<Coord2>> {
    let mut bounds = (0..BOUNDS_PER_SET)
        .map(|_| {
            let x = rng.gen::<f64>() * 900.0;
            let y = rng.gen::<f64>() * 900.0;
            let width = rng.gen::<f64>() * 400.0;
            let height = rng.gen::<f64>() * 400.0;
            Bounds::from_min_max(Coord2(x, y), Coord2(x + width, y + height))
        })
        .collect::<Vec<_>>();
    bounds.sort_by(|first, second| {
        first.min().x().partial_cmp(&second.min().x()).unwrap_or(Ordering::Equal)
    });
    bounds
}

fn write_bounds(kind: &str, index: usize, bounds: &Bounds<Coord2>) {
    println!(
        "box,{kind},{index},{:.17},{:.17},{:.17},{:.17}",
        bounds.min().x(),
        bounds.min().y(),
        bounds.max().x(),
        bounds.max().y(),
    );
}
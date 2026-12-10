use flo_curves::geo::Space1D;

fn main() {
    let space = Space1D::from_data([(0.0..4.0, "a"), (4.0..6.0, "b")]);
    for (name, start, end) in [
        ("empty_inside", 2.0, 2.0),
        ("inverted_inside", 3.0, 1.0),
        ("inverted_after", 5.0, 3.0),
        ("empty_boundary", 4.0, 4.0),
    ] {
        let data: Vec<_> = space.data_in_region(start..end).copied().collect();
        let regions: Vec<_> = space.regions_in_range(start..end)
            .map(|(range, data)| (range.start, range.end, data.into_iter().copied().collect::<Vec<_>>()))
            .collect();
        println!("{name},{data:?},{regions:?}");
    }
}
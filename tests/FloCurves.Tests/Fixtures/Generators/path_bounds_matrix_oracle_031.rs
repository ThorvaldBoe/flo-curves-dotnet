use flo_curves::*;
use flo_curves::bezier::path::*;

fn emit(name: &str, path: &SimpleBezierPath) {
    let exact: (Coord2, Coord2) = path.bounding_box();
    let fast: (Coord2, Coord2) = path.fast_bounding_box();
    println!("bounds,{name},exact,{:.17},{:.17},{:.17},{:.17}",
        exact.0.0, exact.0.1, exact.1.0, exact.1.1);
    println!("bounds,{name},fast,{:.17},{:.17},{:.17},{:.17}",
        fast.0.0, fast.0.1, fast.1.0, fast.1.1);
}

fn main() {
    // Translated and uniformly scaled version of the existing two-section bounds test.
    let open_offset_scaled: SimpleBezierPath = (Coord2(100.0, -200.0), vec![
        (Coord2(100.0, -180.0), Coord2(120.0, -180.0), Coord2(120.0, -200.0)),
        (Coord2(140.0, -200.0), Coord2(150.0, -200.0), Coord2(150.0, -204.0)),
    ]);
    emit("open_offset_scaled", &open_offset_scaled);

    let open_offset_scaled_reversed: SimpleBezierPath = (Coord2(150.0, -204.0), vec![
        (Coord2(150.0, -200.0), Coord2(140.0, -200.0), Coord2(120.0, -200.0)),
        (Coord2(120.0, -180.0), Coord2(100.0, -180.0), Coord2(100.0, -200.0)),
    ]);
    emit("open_offset_scaled_reversed", &open_offset_scaled_reversed);

    let closed_rectangle: SimpleBezierPath = (Coord2(10.0, 20.0), vec![
        (Coord2(40.0/3.0, 20.0), Coord2(50.0/3.0, 20.0), Coord2(20.0, 20.0)),
        (Coord2(20.0, 70.0/3.0), Coord2(20.0, 80.0/3.0), Coord2(20.0, 30.0)),
        (Coord2(50.0/3.0, 30.0), Coord2(40.0/3.0, 30.0), Coord2(10.0, 30.0)),
        (Coord2(10.0, 80.0/3.0), Coord2(10.0, 70.0/3.0), Coord2(10.0, 20.0)),
    ]);
    emit("closed_rectangle", &closed_rectangle);

    let degenerate_point: SimpleBezierPath = (
        Coord2(7.0, -3.0),
        vec![(Coord2(7.0, -3.0), Coord2(7.0, -3.0), Coord2(7.0, -3.0))],
    );
    emit("degenerate_point", &degenerate_point);
}

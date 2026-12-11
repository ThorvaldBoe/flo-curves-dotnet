use flo_curves::bezier::*;
use flo_curves::Coord2;

struct Case { points: [Coord2; 4], initial: f64, final_offset: f64 }

fn cases() -> [Case; 6] {
    [
        Case { points: [Coord2(0.0,0.0), Coord2(1e-8,4e-8), Coord2(-1e-8,3e-8), Coord2(2e-8,0.0)], initial: 1e-9, final_offset: 5e-9 },
        Case { points: [Coord2(0.0,0.0), Coord2(1e8,4e8), Coord2(-1e8,3e8), Coord2(2e8,0.0)], initial: 1e6, final_offset: 5e6 },
        Case { points: [Coord2(1e9,-2e9), Coord2(1_000_001_000.0,-1_999_996_000.0), Coord2(999_999_000.0,-1_999_997_000.0), Coord2(1_000_002_000.0,-2e9)], initial: 10.0, final_offset: 30.0 },
        Case { points: [Coord2(0.0,0.0), Coord2(1.0,0.0), Coord2(-1.0,1e-6), Coord2(0.0,0.0)], initial: 0.1, final_offset: 0.1 },
        Case { points: [Coord2(0.0,0.0), Coord2(0.0,0.0), Coord2(1.0,0.0), Coord2(2.0,0.0)], initial: -0.2, final_offset: 0.2 },
        // A tiny start tangent relative to the ordinary-sized curve. This separates
        // near-stationary endpoint handling from the repeated-control case above.
        Case { points: [Coord2(0.0,0.0), Coord2(1e-9,0.0), Coord2(4.0,2.0), Coord2(5.0,0.0)], initial: 0.25, final_offset: 1.5 },
    ]
}

fn main() {
    for (id, case) in cases().iter().enumerate() {
        let curve = Curve::from_points(case.points[0], (case.points[1], case.points[2]), case.points[3]);
        let output = offset(&curve, case.initial, case.final_offset);
        println!("case,{id},{:.17},{:.17},{}", case.initial, case.final_offset, output.len());
        for (segment, curve) in output.iter().enumerate() {
            let (p0, (p1,p2), p3) = curve.all_points();
            println!("curve,{id},{segment},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                p0.0,p0.1,p1.0,p1.1,p2.0,p2.1,p3.0,p3.1);
        }
    }
}

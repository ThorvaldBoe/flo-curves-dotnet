// Translates the line intersection tests from published flo_curves 0.8.0 (source commit 59e235e20cf1d2de919d257a9eead53f49671128) with roots 0.0.8.
use flo_curves::*;
use flo_curves::line::*;

fn emit(name: &str, value: Option<Coord2>) {
    match value {
        Some(point) => println!("{name},hit,{:.17},{:.17}", point.0, point.1),
        None => println!("{name},none,,"),
    }
}

fn main() {
    emit("line-line-endpoint", line_intersects_line(
        &(Coord2(-1.0, 0.0), Coord2(1.0, 0.0)),
        &(Coord2(0.0, 1.0), Coord2(0.0, 0.0))));
    emit("line-line-interior", line_intersects_line(
        &(Coord2(10.0, 20.0), Coord2(50.0, 60.0)),
        &(Coord2(10.0, 45.0), Coord2(50.0, 35.0))));
    emit("line-ray", line_intersects_ray(
        &(Coord2(10.0, 20.0), Coord2(50.0, 60.0)),
        &(Coord2(10.0, 45.0), Coord2(14.0, 44.0))));
    emit("ray-ray", ray_intersects_ray(
        &(Coord2(10.0, 20.0), Coord2(50.0, 60.0)),
        &(Coord2(10.0, 45.0), Coord2(14.0, 44.0))));
    emit("ray-ray-behind-both-origins", ray_intersects_ray(
        &(Coord2(0.0, 0.0), Coord2(-1.0, 0.0)),
        &(Coord2(2.0, 1.0), Coord2(2.0, 2.0))));
    emit("line-line-disjoint", line_intersects_line(
        &(Coord2(12.0, 13.0), Coord2(24.0, 30.0)),
        &(Coord2(1.0, 1.0), Coord2(0.0, -1.0))));
    emit("line-ray-behind-origin", line_intersects_ray(
        &(Coord2(-1.0, 0.0), Coord2(1.0, 0.0)),
        &(Coord2(0.0, 1.0), Coord2(0.0, 2.0))));
    emit("ray-ray-near-parallel", ray_intersects_ray(
        &(Coord2(0.0, 0.0), Coord2(1.0, 0.0)),
        &(Coord2(0.0, 1e-12), Coord2(1.0, 0.0))));

    for (name, delta) in [
        ("below", f64::from_bits(2e-12f64.to_bits() - 1)),
        ("equal", 2e-12),
        ("above", f64::from_bits(2e-12f64.to_bits() + 1)),
    ] {
        let line = (Coord2(0.0, 0.0), Coord2(1.0, 0.0));
        let shallow = (Coord2(0.0, delta / 2.0), Coord2(1.0, -delta / 2.0));
        emit(&format!("line-line-divisor-{name}"), line_intersects_line(&line, &shallow));
        emit(&format!("line-ray-divisor-{name}"), line_intersects_ray(&line, &shallow));
        emit(&format!("ray-ray-divisor-{name}"), ray_intersects_ray(&line, &shallow));
    }
}

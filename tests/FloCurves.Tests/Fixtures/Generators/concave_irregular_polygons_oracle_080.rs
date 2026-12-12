use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

fn polygon_ray_cast(vertices: Vec<Coord2>) -> impl Fn(Coord2, Coord2) -> Vec<RayCollision<Coord2, usize>> {
    move |from: Coord2, to: Coord2| {
        let ray = to - from;
        let mut collisions = Vec::new();
        for index in 0..vertices.len() {
            let start = vertices[index];
            let edge = vertices[(index + 1) % vertices.len()] - start;
            let delta = start - from;
            let determinant = ray.0 * edge.1 - ray.1 * edge.0;
            if determinant.abs() < 1.0e-12 { continue; }

            let ray_position = (delta.0 * edge.1 - delta.1 * edge.0) / determinant;
            let edge_position = (delta.0 * ray.1 - delta.1 * ray.0) / determinant;
            if edge_position < -1.0e-12 || edge_position > 1.0 + 1.0e-12 { continue; }
            collisions.push((ray_position, RayCollision::new(from + ray * ray_position, index)));
        }

        collisions.sort_by(|a, b| a.0.partial_cmp(&b.0).unwrap());
        collisions.into_iter().map(|(_, hit)| hit).collect()
    }
}

fn emit(case_id: usize, center: Coord2, vertices: Vec<Coord2>) {
    let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
        center, &FillSettings::default(), polygon_ray_cast(vertices));
    let paths = paths.expect("concave fill returned None");
    println!("case,{case_id},{}", paths.len());
    for (path_index, path) in paths.iter().enumerate() {
        let curves = path.to_curves::<Curve<Coord2>>();
        println!("path,{path_index},{}", curves.len());
        for (curve_index, curve) in curves.iter().enumerate() {
            println!("curve,{path_index},{curve_index},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                curve.start_point().0, curve.start_point().1,
                curve.control_points().0.0, curve.control_points().0.1,
                curve.control_points().1.0, curve.control_points().1.1,
                curve.end_point().0, curve.end_point().1);
        }
    }

    if case_id == 0 {
        let contour = PathContour::from_path(paths.clone(), ContourSize(101, 101));
        for &(x, y) in &[(10, 20), (50, 20), (90, 20), (10, 80), (50, 80), (90, 80)] {
            let inside = contour_point_is_inside(&contour, ContourPosition(x, y));
            println!("topology,{x},{y},{inside}");
        }
    }

    if case_id == 2 || case_id == 10 {
        let contour = PathContour::from_path(paths.clone(), ContourSize(101, 101));
        for &(x, y) in &[(20, 60), (80, 40)] {
            let inside = contour_point_is_inside(&contour, ContourPosition(x, y));
            println!("topology,{x},{y},{inside}");
        }
    }

    if case_id == 11 || case_id == 12 {
        let (size, samples): (ContourSize, &[(usize, usize)]) = if case_id == 11 {
            (ContourSize(176, 105), &[(15, 55), (170, 50)])
        } else {
            (ContourSize(191, 117), &[(15, 55), (185, 55)])
        };
        let contour = PathContour::from_path(paths.clone(), size);
        for &(x, y) in samples {
            let inside = contour_point_is_inside(&contour, ContourPosition(x, y));
            println!("topology,{x},{y},{inside}");
        }
    }
}

fn main() {
    emit(0, Coord2(12.0, 50.0), vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 20.0), Coord2(25.0, 20.0),
        Coord2(25.0, 80.0), Coord2(100.0, 80.0), Coord2(100.0, 100.0), Coord2(0.0, 100.0),
    ]);
    emit(1, Coord2(10.0, 50.0), vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 20.0), Coord2(20.0, 20.0),
        Coord2(20.0, 40.0), Coord2(80.0, 40.0), Coord2(80.0, 60.0), Coord2(30.0, 60.0),
        Coord2(30.0, 80.0), Coord2(100.0, 80.0), Coord2(100.0, 100.0), Coord2(0.0, 100.0),
    ]);
    emit(2, Coord2(20.0, 60.0), vec![
        Coord2(0.0, 0.0), Coord2(100.0, 0.0), Coord2(100.0, 30.0), Coord2(45.0, 38.0),
        Coord2(100.0, 48.0), Coord2(100.0, 100.0), Coord2(0.0, 100.0),
    ]);
    emit(3, Coord2(20.0, 60.0), vec![
        Coord2(0.0, 0.0), Coord2(120.0, 0.0), Coord2(120.0, 120.0), Coord2(80.0, 120.0),
        Coord2(80.0, 30.0), Coord2(40.0, 30.0), Coord2(40.0, 120.0), Coord2(0.0, 120.0),
    ]);
    emit(4, Coord2(15.0, 50.0), vec![
        Coord2(0.0, 0.0), Coord2(140.0, 0.0), Coord2(140.0, 100.0), Coord2(110.0, 100.0),
        Coord2(110.0, 30.0), Coord2(85.0, 30.0), Coord2(85.0, 80.0), Coord2(60.0, 80.0),
        Coord2(60.0, 20.0), Coord2(30.0, 20.0), Coord2(30.0, 100.0), Coord2(0.0, 100.0),
    ]);
    emit(5, Coord2(20.0, 80.0), vec![
        Coord2(0.0, 0.0), Coord2(0.0, 120.0), Coord2(50.0, 120.0), Coord2(50.0, 40.0),
        Coord2(90.0, 40.0), Coord2(90.0, 120.0), Coord2(140.0, 120.0), Coord2(140.0, 0.0),
    ]);
    emit(6, Coord2(262.0, 225.0), vec![
        Coord2(250.0, 175.0), Coord2(390.0, 175.0), Coord2(390.0, 193.0),
        Coord2(278.0, 193.0), Coord2(278.0, 213.0), Coord2(365.0, 213.0),
        Coord2(365.0, 233.0), Coord2(295.0, 233.0), Coord2(295.0, 253.0),
        Coord2(380.0, 253.0), Coord2(380.0, 275.0), Coord2(250.0, 275.0),
    ]);
    emit(7, Coord2(10.0, 40.0), vec![
        Coord2(0.0, 0.0), Coord2(140.0, 0.0), Coord2(140.0, 100.0), Coord2(125.0, 100.0),
        Coord2(125.0, 25.0), Coord2(105.0, 25.0), Coord2(105.0, 85.0), Coord2(90.0, 85.0),
        Coord2(90.0, 15.0), Coord2(70.0, 15.0), Coord2(70.0, 70.0), Coord2(52.0, 70.0),
        Coord2(52.0, 35.0), Coord2(34.0, 35.0), Coord2(34.0, 100.0), Coord2(0.0, 100.0),
    ]);
    emit(8, Coord2(80.0, 80.0), vec![
        Coord2(80.0, 15.0), Coord2(98.0, 50.0), Coord2(136.0, 35.0), Coord2(118.0, 70.0),
        Coord2(145.0, 80.0), Coord2(118.0, 92.0), Coord2(136.0, 125.0), Coord2(98.0, 110.0),
        Coord2(80.0, 145.0), Coord2(62.0, 110.0), Coord2(24.0, 125.0), Coord2(42.0, 92.0),
        Coord2(15.0, 80.0), Coord2(42.0, 68.0), Coord2(24.0, 35.0), Coord2(62.0, 50.0),
    ]);
    emit(9, Coord2(10.0, 30.0), vec![
        Coord2(0.0, 0.0), Coord2(160.0, 0.0), Coord2(160.0, 120.0), Coord2(145.0, 120.0),
        Coord2(145.0, 30.0), Coord2(125.0, 30.0), Coord2(125.0, 100.0), Coord2(105.0, 100.0),
        Coord2(105.0, 15.0), Coord2(85.0, 15.0), Coord2(85.0, 85.0), Coord2(65.0, 85.0),
        Coord2(65.0, 45.0), Coord2(45.0, 45.0), Coord2(45.0, 110.0), Coord2(25.0, 110.0),
        Coord2(25.0, 60.0), Coord2(0.0, 60.0),
    ]);
    emit(10, Coord2(20.0, 60.0), vec![
        Coord2(0.0, 0.0), Coord2(0.0, 100.0), Coord2(100.0, 100.0),
        Coord2(100.0, 48.0), Coord2(45.0, 38.0), Coord2(100.0, 30.0), Coord2(100.0, 0.0),
    ]);
    emit(11, Coord2(12.0, 52.0), vec![
        Coord2(0.0, 0.0), Coord2(175.0, 0.0), Coord2(175.0, 14.0), Coord2(52.0, 21.0),
        Coord2(153.0, 29.0), Coord2(151.0, 35.0), Coord2(37.0, 32.0), Coord2(34.0, 68.0),
        Coord2(164.0, 76.0), Coord2(162.0, 89.0), Coord2(0.0, 104.0),
    ]);
    emit(12, Coord2(12.0, 55.0), vec![
        Coord2(0.0, 0.0), Coord2(190.0, 0.0), Coord2(190.0, 16.0), Coord2(43.0, 22.0),
        Coord2(164.0, 28.0), Coord2(161.0, 36.0), Coord2(31.0, 33.0), Coord2(29.0, 61.0),
        Coord2(154.0, 66.0), Coord2(151.0, 73.0), Coord2(45.0, 70.0), Coord2(41.0, 90.0),
        Coord2(190.0, 100.0), Coord2(188.0, 116.0), Coord2(0.0, 108.0),
    ]);
}

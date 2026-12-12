use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;

fn circle(center: Coord2, radius: f64, from: Coord2, to: Coord2) -> Vec<RayCollision<Coord2, usize>> {
    let from = from - center;
    let to = to - center;
    let dx = to.0 - from.0;
    let dy = to.1 - from.1;
    let dr = (dx*dx + dy*dy).sqrt();
    let d = from.0*to.1 - to.0*from.1;
    let root = (radius*radius*dr*dr - d*d).sqrt();
    let xc1 = (d*dy + dy.signum()*dx*root)/(dr*dr);
    let xc2 = (d*dy - dy.signum()*dx*root)/(dr*dr);
    let yc1 = (-d*dx + dy.abs()*root)/(dr*dr);
    let yc2 = (-d*dx - dy.abs()*root)/(dr*dr);
    vec![
        RayCollision::new(Coord2(xc1, yc1) + center, 0),
        RayCollision::new(Coord2(xc2, yc2) + center, 0)
    ]
}

fn main() {
    let center = Coord2(10.0, 10.0);
    for (name, seed, is_doughnut) in [
        ("circle-center", center, false),
        ("circle-offset", center + Coord2(50.0, 70.0), false),
        ("doughnut", center + Coord2(60.0, 0.0), true),
    ] {
        let paths = flood_fill_concave::<SimpleBezierPath, _, _, _, _>(
            seed, &FillSettings::default(), |from, to| {
                let enclosing = circle(center, 200.0, from, to);
                let outer = circle(center, 100.0, from, to);
                let ray = to - from;
                let omit_outer = (ray.0 / ray.1).abs() < 0.01;
                if is_doughnut {
                    let inner = circle(center, 50.0, from, to);
                    if omit_outer { inner.into_iter().chain(enclosing).collect() }
                    else { inner.into_iter().chain(enclosing).chain(outer).collect() }
                } else if omit_outer { enclosing }
                else { enclosing.into_iter().chain(outer).collect() }
            }
        );
        match paths {
            None => println!("case,{name},None"),
            Some(paths) => {
                println!("case,{name},{}", paths.len());
                for (path_i, path) in paths.iter().enumerate() {
                    let curves = path.to_curves::<Curve<Coord2>>();
                    println!("path,{name},{path_i},{}", curves.len());
                    for (curve_i, c) in curves.iter().enumerate() {
                        println!("curve,{name},{path_i},{curve_i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",
                            c.start_point().0,c.start_point().1,
                            c.control_points().0.0,c.control_points().0.1,
                            c.control_points().1.0,c.control_points().1.1,
                            c.end_point().0,c.end_point().1);
                    }
                }
                let contour = PathContour::from_path(paths, ContourSize(211, 211));
                for &(x,y) in &[(10,10),(10,60),(10,110),(10,160),(10,210)] {
                    println!("topology,{name},{x},{y},{}",
                        contour_point_is_inside(&contour, ContourPosition(x,y)));
                }
            }
        }
    }
}

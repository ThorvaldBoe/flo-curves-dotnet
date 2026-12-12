use flo_curves::*;
use flo_curves::bezier::*;
use flo_curves::bezier::path::*;
use flo_curves::bezier::path::algorithms::*;
use flo_curves::bezier::rasterize::*;
use flo_curves::bezier::vectorize::*;
fn ray_cast(loops: &[Vec<Coord2>], from: Coord2, to: Coord2) -> Vec<RayCollision<Coord2, usize>> {
    let ray=to-from; let mut hits=Vec::new(); let mut edge_id=0;
    for vertices in loops { for index in 0..vertices.len() {
        let start=vertices[index]; let edge=vertices[(index+1)%vertices.len()]-start; let delta=start-from;
        let determinant=ray.0*edge.1-ray.1*edge.0;
        if determinant.abs()>=1.0e-12 { let rp=(delta.0*edge.1-delta.1*edge.0)/determinant; let ep=(delta.0*ray.1-delta.1*ray.0)/determinant;
            if ep>=-1.0e-12 && ep<=1.0+1.0e-12 { hits.push((rp,RayCollision::new(from+ray*rp,edge_id))); }
        } edge_id+=1;
    }}
    hits.sort_by(|a,b|a.0.partial_cmp(&b.0).unwrap()); hits.into_iter().map(|(_,hit)|hit).collect()
}
fn main() {
    let loops=vec![
        vec![Coord2(0.0,0.0),Coord2(120.0,0.0),Coord2(120.0,120.0),Coord2(0.0,120.0)],
        vec![Coord2(20.0,20.0),Coord2(20.0,100.0),Coord2(100.0,100.0),Coord2(100.0,20.0)],
        vec![Coord2(40.0,40.0),Coord2(80.0,40.0),Coord2(80.0,80.0),Coord2(40.0,80.0)],
        vec![Coord2(50.0,50.0),Coord2(50.0,70.0),Coord2(70.0,70.0),Coord2(70.0,50.0)],
    ];
    let cases=[("outer_shell",10.0,10.0),("first_hole",30.0,30.0),("island",45.0,45.0),("inner_hole",60.0,60.0),("outer_edge",0.0,60.0),("hole_edge",20.0,30.0),("island_edge",40.0,45.0),("inner_hole_vertex",50.0,50.0)];
    for (case_i,(name,x,y)) in cases.iter().enumerate() {
        let paths=flood_fill_concave::<SimpleBezierPath,_,_,_,_>(Coord2(*x,*y),&FillSettings::default(),|from,to|ray_cast(&loops,from,to)).expect("None");
        println!("case,{name},{x:.17},{y:.17},{}",paths.len());
        for (path_i,path) in paths.iter().enumerate() { let curves=path.to_curves::<Curve<Coord2>>(); println!("path,{case_i},{path_i},{}",curves.len());
            for (curve_i,c) in curves.iter().enumerate() { println!("curve,{case_i},{path_i},{curve_i},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17},{:.17}",c.start_point().0,c.start_point().1,c.control_points().0.0,c.control_points().0.1,c.control_points().1.0,c.control_points().1.1,c.end_point().0,c.end_point().1); }
        }
        let contour=PathContour::from_path(paths,ContourSize(121,121));
        for &(qx,qy) in &[(10,10),(30,30),(45,45),(60,60),(110,110),(20,30),(40,45),(50,50),(70,60)] { println!("topology,{case_i},{qx},{qy},{}",contour_point_is_inside(&contour,ContourPosition(qx,qy))); }
    }
}

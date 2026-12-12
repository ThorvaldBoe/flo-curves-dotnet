use flo_curves::{Coord2, Coordinate2D};
use flo_curves::bezier::{fit_curve, BezierCurve, Curve};
fn emit(name:&str, points:&[Coord2]) {
    let curves=fit_curve::<Curve<Coord2>>(points,0.0).expect("fit result");
    println!("case,{name},{}",curves.len());
    for (i,c) in curves.iter().enumerate() { let (a,b)=c.control_points(); let s=c.start_point(); let e=c.end_point(); println!("curve,{name},{i},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e},{:.17e}",s.x(),s.y(),a.x(),a.y(),b.x(),b.y(),e.x(),e.y()); }
}
fn main() {
    let eps=f64::from_bits(1);
    let cases=[("pow2_m500",2.0_f64.powi(-500)),("pow2_m510",2.0_f64.powi(-510)),("pow2_m511",2.0_f64.powi(-511)),("pow2_m512",2.0_f64.powi(-512)),("pow2_m520",2.0_f64.powi(-520)),("pow2_m530",2.0_f64.powi(-530)),("pow2_m531",2.0_f64.powi(-531)),("pow2_m532",2.0_f64.powi(-532)),("pow2_m533",2.0_f64.powi(-533)),("pow2_m534",2.0_f64.powi(-534)),("pow2_m535",2.0_f64.powi(-535)),("pow2_m536",2.0_f64.powi(-536)),("pow2_m537",2.0_f64.powi(-537)),("pow2_m538",2.0_f64.powi(-538)),("pow2_m539",2.0_f64.powi(-539)),("pow2_m540",2.0_f64.powi(-540)),("pow2_m541",2.0_f64.powi(-541)),("pow2_m542",2.0_f64.powi(-542)),("pow2_m543",2.0_f64.powi(-543)),("pow2_m544",2.0_f64.powi(-544)),("pow2_m545",2.0_f64.powi(-545)),("pow2_m546",2.0_f64.powi(-546)),("pow2_m547",2.0_f64.powi(-547)),("pow2_m548",2.0_f64.powi(-548)),("pow2_m549",2.0_f64.powi(-549)),("pow2_m550",2.0_f64.powi(-550)),("min_normal",f64::MIN_POSITIVE),("min_subnormal",eps)];
    let xy=[(0.0,0.0),(1.0,1.0),(2.0,2.0),(3.0,2.0),(4.0,1.0),(5.0,0.0),(6.0,-1.0),(7.0,-1.0),(8.0,0.0)];
    for (name,scale) in cases { let points=xy.iter().map(|(x,y)|Coord2(x*scale,y*scale)).collect::<Vec<_>>(); emit(name,&points); }
}
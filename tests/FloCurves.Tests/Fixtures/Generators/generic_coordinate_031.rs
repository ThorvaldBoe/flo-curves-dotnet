use flo_curves::Coordinate;
use std::ops::{Add, Mul, Sub};

#[derive(Clone, Copy, PartialEq)]
struct Probe3(f64, f64, f64);
impl Add for Probe3 { type Output=Self; fn add(self, other:Self)->Self { Self(self.0+other.0,self.1+other.1,self.2+other.2) } }
impl Sub for Probe3 { type Output=Self; fn sub(self, other:Self)->Self { Self(self.0-other.0,self.1-other.1,self.2-other.2) } }
impl Mul<f64> for Probe3 { type Output=Self; fn mul(self, scale:f64)->Self { Self(self.0*scale,self.1*scale,self.2*scale) } }
impl Coordinate for Probe3 {
    fn from_components(c:&[f64])->Self { Self(c[0],c[1],c[2]) }
    fn origin()->Self { Self(0.0,0.0,0.0) }
    fn len()->usize { 3 }
    fn get(&self,index:usize)->f64 { match index {0=>self.0,1=>self.1,2=>self.2,_=>panic!("bad component")} }
    fn from_biggest_components(a:Self,b:Self)->Self { Self(if a.0>b.0{a.0}else{b.0},if a.1>b.1{a.1}else{b.1},if a.2>b.2{a.2}else{b.2}) }
    fn from_smallest_components(a:Self,b:Self)->Self { Self(if a.0<b.0{a.0}else{b.0},if a.1<b.1{a.1}else{b.1},if a.2<b.2{a.2}else{b.2}) }
}
#[derive(Clone, Copy, PartialEq)]
struct Probe5(f64, f64, f64, f64, f64);
impl Add for Probe5 { type Output=Self; fn add(self, other:Self)->Self { Self(self.0+other.0,self.1+other.1,self.2+other.2,self.3+other.3,self.4+other.4) } }
impl Sub for Probe5 { type Output=Self; fn sub(self, other:Self)->Self { Self(self.0-other.0,self.1-other.1,self.2-other.2,self.3-other.3,self.4-other.4) } }
impl Mul<f64> for Probe5 { type Output=Self; fn mul(self, scale:f64)->Self { Self(self.0*scale,self.1*scale,self.2*scale,self.3*scale,self.4*scale) } }
impl Coordinate for Probe5 {
    fn from_components(c:&[f64])->Self { Self(c[0],c[1],c[2],c[3],c[4]) }
    fn origin()->Self { Self(0.0,0.0,0.0,0.0,0.0) }
    fn len()->usize { 5 }
    fn get(&self,index:usize)->f64 { match index {0=>self.0,1=>self.1,2=>self.2,3=>self.3,4=>self.4,_=>panic!("bad component")} }
    fn from_biggest_components(a:Self,b:Self)->Self { Self(if a.0>b.0{a.0}else{b.0},if a.1>b.1{a.1}else{b.1},if a.2>b.2{a.2}else{b.2},if a.3>b.3{a.3}else{b.3},if a.4>b.4{a.4}else{b.4}) }
    fn from_smallest_components(a:Self,b:Self)->Self { Self(if a.0<b.0{a.0}else{b.0},if a.1<b.1{a.1}else{b.1},if a.2<b.2{a.2}else{b.2},if a.3<b.3{a.3}else{b.3},if a.4<b.4{a.4}else{b.4}) }
}
fn encode(x:f64)->String { if x.is_nan(){"nan".into()} else if x==f64::INFINITY{"+inf".into()} else if x==f64::NEG_INFINITY{"-inf".into()} else {format!("{:016X}",x.to_bits())} }
fn emit(id:&str,p:Probe3){println!("{id},{},{},{}",encode(p.0),encode(p.1),encode(p.2));}
fn emit5(id:&str,p:Probe5){println!("{id},{},{},{},{},{}",encode(p.0),encode(p.1),encode(p.2),encode(p.3),encode(p.4));}
fn main(){
    let a=Probe3(1.0,2.0,2.0); let b=Probe3(4.0,6.0,5.0);
    println!("dot,default,{}",encode(a.dot(&b)));
    println!("magnitude,default,{}",encode(a.magnitude()));
    println!("distance,default,{}",encode(a.distance_to(&b)));
    emit("unit",a.to_unit_vector());
    emit("unit_zero",Probe3::origin().to_unit_vector());
    println!("is_nan,finite,{}",a.is_nan());
    println!("is_nan,nan_component,{}",Probe3(1.0,f64::NAN,2.0).is_nan());
    println!("is_nan,infinity,{}",Probe3(1.0,f64::INFINITY,2.0).is_nan());
    emit("round",Probe3(1.25,-2.75,3.5).round(0.5));
    println!("near,boundary,{}",a.is_near_to(&Probe3(4.0,6.0,5.0),f64::sqrt(34.0)));
    println!("near,below,{}",a.is_near_to(&Probe3(4.0,6.0,5.0),f64::from_bits(f64::sqrt(34.0).to_bits()-1)));
    let biggest=Probe3::from_biggest_components(Probe3(f64::NAN,3.0,f64::NAN),Probe3(4.0,f64::NAN,6.0));
    let smallest=Probe3::from_smallest_components(Probe3(f64::NAN,3.0,f64::NAN),Probe3(4.0,f64::NAN,6.0));
    emit("biggest_nan_order",biggest); emit("smallest_nan_order",smallest);
    let points=[Probe3(1.0,10.0,-1.0),Probe3(2.0,20.0,-2.0),Probe3(3.0,30.0,-3.0)];
    let weights:[(&str,&[f64]);4]=[("two",&[0.5,0.5]),("four",&[0.1,0.2,0.3,0.4]),("wide",&[0.05,0.1,0.15,0.2,0.2,0.15,0.15]),("nan",&[0.0,f64::NAN,0.0])];
    for (name,w) in weights { for (i,p) in Probe3::smooth(&points,w).iter().enumerate(){println!("smooth,{name},{i},{},{},{}",encode(p.0),encode(p.1),encode(p.2));} }

    let five_a=Probe5(1.0,2.0,3.0,4.0,5.0); let five_b=Probe5(6.0,4.0,3.0,2.0,1.0);
    println!("five,dot,{}",encode(five_a.dot(&five_b)));
    println!("five,magnitude,{}",encode(five_a.magnitude()));
    println!("five,distance,{}",encode(five_a.distance_to(&five_b)));
    emit5("five,unit",five_a.to_unit_vector());
    emit5("five,unit_zero",Probe5::origin().to_unit_vector());
    println!("five,is_nan_last,{}",Probe5(1.0,2.0,3.0,4.0,f64::NAN).is_nan());
    println!("five,is_nan_infinity,{}",Probe5(1.0,2.0,3.0,4.0,f64::INFINITY).is_nan());
    emit5("five,round",Probe5(0.5,-0.5,1.5,-1.5,2.5).round(1.0));
    println!("five,near,boundary,{}",five_a.is_near_to(&five_b,7.0));
    println!("five,near,below,{}",five_a.is_near_to(&five_b,f64::from_bits(7.0f64.to_bits()-1)));
    let five_points=[Probe5(1.0,10.0,100.0,-1.0,-10.0),Probe5(2.0,20.0,200.0,-2.0,-20.0),Probe5(3.0,30.0,300.0,-3.0,-30.0)];
    for (i,p) in Probe5::smooth(&five_points,&[0.1,0.2,0.3,0.4]).iter().enumerate(){emit5(&format!("five,smooth,{i}"),*p);}
}

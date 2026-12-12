use flo_curves::bezier::path::*;
use flo_curves::Coord2;
use std::env;

fn main() {
    let case = env::args().nth(1).expect("case name");
    let path = match case.as_str() {
        "horizontal" => (Coord2(0.0,0.0), vec![(Coord2(3.0,0.0),Coord2(6.0,0.0),Coord2(9.0,0.0))]),
        "vertical" => (Coord2(0.0,0.0), vec![(Coord2(0.0,3.0),Coord2(0.0,6.0),Coord2(0.0,9.0))]),
        "diagonal" => (Coord2(0.0,0.0), vec![(Coord2(3.0,4.0),Coord2(6.0,8.0),Coord2(9.0,12.0))]),
        "constant" => (Coord2(2.0,3.0), vec![(Coord2(2.0,3.0),Coord2(2.0,3.0),Coord2(2.0,3.0))]),
        "origin-constant" => (Coord2(0.0,0.0), vec![(Coord2(0.0,0.0),Coord2(0.0,0.0),Coord2(0.0,0.0))]),
        "unit-x" => (Coord2(1.0,0.0), vec![(Coord2(1.0,0.0),Coord2(1.0,0.0),Coord2(1.0,0.0))]),
        "unit-y" => (Coord2(0.0,1.0), vec![(Coord2(0.0,1.0),Coord2(0.0,1.0),Coord2(0.0,1.0))]),
        "unit-diag" => (Coord2(1.0,1.0), vec![(Coord2(1.0,1.0),Coord2(1.0,1.0),Coord2(1.0,1.0))]),
        "half-diag" => (Coord2(0.5,0.5), vec![(Coord2(0.5,0.5),Coord2(0.5,0.5),Coord2(0.5,0.5))]),
        "quarter-x" => (Coord2(0.25,0.0), vec![(Coord2(0.25,0.0),Coord2(0.25,0.0),Coord2(0.25,0.0))]),
        "quarter-diag" => (Coord2(0.25,0.25), vec![(Coord2(0.25,0.25),Coord2(0.25,0.25),Coord2(0.25,0.25))]),
        "two-x" => (Coord2(2.0,0.0), vec![(Coord2(2.0,0.0),Coord2(2.0,0.0),Coord2(2.0,0.0))]),
        "tiny-140" => (Coord2(1e-140,0.0), vec![(Coord2(1e-140,0.0),Coord2(1e-140,0.0),Coord2(1e-140,0.0))]),
        "tiny-145" => (Coord2(1e-145,0.0), vec![(Coord2(1e-145,0.0),Coord2(1e-145,0.0),Coord2(1e-145,0.0))]),
        "tiny-146" => (Coord2(1e-146,0.0), vec![(Coord2(1e-146,0.0),Coord2(1e-146,0.0),Coord2(1e-146,0.0))]),
        "tiny-146-12" => (Coord2(1.2e-146,0.0), vec![(Coord2(1.2e-146,0.0),Coord2(1.2e-146,0.0),Coord2(1.2e-146,0.0))]),
        "tiny-146-15" => (Coord2(1.5e-146,0.0), vec![(Coord2(1.5e-146,0.0),Coord2(1.5e-146,0.0),Coord2(1.5e-146,0.0))]),
        "tiny-146-20" => (Coord2(2e-146,0.0), vec![(Coord2(2e-146,0.0),Coord2(2e-146,0.0),Coord2(2e-146,0.0))]),
        "tiny-146-50" => (Coord2(5e-146,0.0), vec![(Coord2(5e-146,0.0),Coord2(5e-146,0.0),Coord2(5e-146,0.0))]),
        "tiny-146-80" => (Coord2(8e-146,0.0), vec![(Coord2(8e-146,0.0),Coord2(8e-146,0.0),Coord2(8e-146,0.0))]),
        "tiny-147" => (Coord2(1e-147,0.0), vec![(Coord2(1e-147,0.0),Coord2(1e-147,0.0),Coord2(1e-147,0.0))]),
        "tiny-150" => (Coord2(1e-150,0.0), vec![(Coord2(1e-150,0.0),Coord2(1e-150,0.0),Coord2(1e-150,0.0))]),
        "tiny-160" => (Coord2(1e-160,0.0), vec![(Coord2(1e-160,0.0),Coord2(1e-160,0.0),Coord2(1e-160,0.0))]),
        "tiny-162" => (Coord2(1e-162,0.0), vec![(Coord2(1e-162,0.0),Coord2(1e-162,0.0),Coord2(1e-162,0.0))]),
        "tiny-146-12" => (Coord2(1.2e-146,0.0), vec![(Coord2(1.2e-146,0.0),Coord2(1.2e-146,0.0),Coord2(1.2e-146,0.0))]),
        "tiny-146-15" => (Coord2(1.5e-146,0.0), vec![(Coord2(1.5e-146,0.0),Coord2(1.5e-146,0.0),Coord2(1.5e-146,0.0))]),
        "tiny-146-20" => (Coord2(2e-146,0.0), vec![(Coord2(2e-146,0.0),Coord2(2e-146,0.0),Coord2(2e-146,0.0))]),
        "tiny-146-50" => (Coord2(5e-146,0.0), vec![(Coord2(5e-146,0.0),Coord2(5e-146,0.0),Coord2(5e-146,0.0))]),
        "tiny-146-80" => (Coord2(8e-146,0.0), vec![(Coord2(8e-146,0.0),Coord2(8e-146,0.0),Coord2(8e-146,0.0))]),
        _ => panic!("unknown case"),
    };
    eprintln!("START,{case}");
    let output = stroke_path::<SimpleBezierPath, Coord2>(&path, 0.0, &StrokeOptions::default());
    eprintln!("DONE,{case},{}", output.len());
    println!("case,{case},{}", output.len());
    for (path_index, item) in output.iter().enumerate() {
        println!("path,{case},{path_index},{},{}", item.0.0,item.0.1);
        let mut start=item.0;
        for (index,(c1,c2,end)) in item.1.iter().enumerate() {
            println!("segment,{case},{path_index},{index},{},{},{},{},{},{},{},{}",start.0,start.1,c1.0,c1.1,c2.0,c2.1,end.0,end.1);
            start=*end;
        }
    }
}

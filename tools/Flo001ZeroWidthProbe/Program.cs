using FloCurves;
using FloCurves.V0_8_0.Bezier.Path;

if (args.Length != 1)
    throw new ArgumentException("Pass one of: horizontal, vertical, diagonal, constant, origin-constant");

var caseName = args[0];
var path = caseName switch
{
    "horizontal" => BezierPath<Coord2>.FromPoints(new(0, 0),
        [new PathSegment<Coord2>(new(3, 0), new(6, 0), new(9, 0))]),
    "vertical" => BezierPath<Coord2>.FromPoints(new(0, 0),
        [new PathSegment<Coord2>(new(0, 3), new(0, 6), new(0, 9))]),
    "diagonal" => BezierPath<Coord2>.FromPoints(new(0, 0),
        [new PathSegment<Coord2>(new(3, 4), new(6, 8), new(9, 12))]),
    "constant" => BezierPath<Coord2>.FromPoints(new(2, 3),
        [new PathSegment<Coord2>(new(2, 3), new(2, 3), new(2, 3))]),
    "origin-constant" => BezierPath<Coord2>.FromPoints(new(0, 0),
        [new PathSegment<Coord2>(new(0, 0), new(0, 0), new(0, 0))]),
    _ => throw new ArgumentOutOfRangeException(nameof(caseName), caseName, "Unknown probe case")
};

Console.Error.WriteLine($"START,{caseName}");
var result = PathStroking.StrokePath(path, 0d, new StrokeOptions());
Console.Error.WriteLine($"DONE,{caseName},{result.Count}");
Console.WriteLine($"RESULT,{caseName},{result.Count}");

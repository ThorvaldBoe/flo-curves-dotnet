namespace FloCurves.V0_3_1.Bezier.Path;

/// <summary>The winding direction of an input perimeter in 0.3.1 path arithmetic.</summary>
public enum PathDirection { Clockwise, Anticlockwise }

/// <summary>Identifies an input path set and its source path winding.</summary>
public readonly record struct PathLabel(uint Number, PathDirection Direction);

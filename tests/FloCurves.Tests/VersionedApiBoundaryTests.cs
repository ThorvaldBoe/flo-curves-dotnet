using FloCurves.Geometry;

namespace FloCurves.Tests;

public class VersionedApiBoundaryTests
{
    [Fact]
    public void ArbitraryDegreeBezierOperationsStayWithinThe080Baseline()
    {
        Assert.Null(typeof(FloCurves.V0_3_1.Bezier.BezierAlgorithms).GetMethod("DeCasteljauN"));
        Assert.NotNull(typeof(FloCurves.V0_8_0.Bezier.BezierAlgorithms).GetMethod("DeCasteljauN"));
    }

    [Fact]
    public void DistanceFieldAndScaledWrappersKeepPrivateSourceStorageOffPublicApi()
    {
        var types = new[]
        {
            typeof(FloCurves.V0_8_0.Rasterize.MarchingParabolaDistanceField),
            typeof(FloCurves.Supplemental.V0_3_1.Rasterize.MarchingParabolaDistanceField),
            typeof(FloCurves.V0_8_0.Vectorize.ScaledContour<FloCurves.V0_8_0.Vectorize.ISampledContour>),
            typeof(FloCurves.V0_8_0.Vectorize.ScaledColumnContour<FloCurves.V0_8_0.Vectorize.IColumnSampledContour>),
            typeof(FloCurves.V0_8_0.Vectorize.ScaledDistanceField<FloCurves.V0_8_0.Vectorize.CircularDistanceField>),
            typeof(FloCurves.V0_8_0.Vectorize.ColumnScaledDistanceField<FloCurves.V0_8_0.Vectorize.CircularDistanceField>),
            typeof(FloCurves.Supplemental.V0_3_1.Vectorize.ScaledContour<FloCurves.Supplemental.V0_3_1.Vectorize.ISampledContour>),
            typeof(FloCurves.Supplemental.V0_3_1.Vectorize.ScaledColumnContour<FloCurves.Supplemental.V0_3_1.Vectorize.IColumnSampledContour>),
            typeof(FloCurves.Supplemental.V0_3_1.Vectorize.ScaledDistanceField<FloCurves.Supplemental.V0_3_1.Vectorize.ISampledSignedDistanceField<FloCurves.Supplemental.V0_3_1.Vectorize.ISampledContour>>),
            typeof(FloCurves.Supplemental.V0_3_1.Vectorize.ColumnScaledDistanceField<FloCurves.Supplemental.V0_3_1.Vectorize.ISampledSignedDistanceField<FloCurves.Supplemental.V0_3_1.Vectorize.IColumnSampledContour>>)
        };

        foreach (var type in types)
        {
            Assert.Null(type.GetProperty("SquaredDistances", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
            Assert.Null(type.GetProperty("SourceContour", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
            Assert.Null(type.GetProperty("SourceDistanceField", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
        }
    }

    [Fact]
    public void CurveWalkingAndDistortionAreNotExposedAs031BaselineApis()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).Assembly;

        Assert.Null(assembly.GetType("FloCurves.V0_3_1.Bezier.CurveWalking"));
        Assert.Null(assembly.GetType("FloCurves.V0_3_1.Bezier.CurveDistortion"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Bezier.CurveWalking"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Bezier.CurveDistortion"));
    }

    [Fact]
    public void GeometryHelpersAbsentFrom031BaselineRemainSupplemental()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).Assembly;

        foreach (var typeName in new[] { "Coord3", "Interval1D", "Space1D`1", "SweepOperations" })
        {
            Assert.Null(assembly.GetType($"FloCurves.V0_3_1.Geometry.{typeName}"));
            Assert.NotNull(assembly.GetType($"FloCurves.Supplemental.V0_3_1.Geometry.{typeName}"));
        }
    }

    [Fact]
    public void OneDimensionalCoordinateHelperRemainsSupplementalInBothBaselines()
    {
        var assembly = typeof(FloCurves.V0_8_0.Bezier.Curve<Coord2>).Assembly;

        Assert.Null(assembly.GetType("FloCurves.V0_3_1.Geometry.Coord1"));
        Assert.Null(assembly.GetType("FloCurves.V0_8_0.Geometry.Coord1"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Geometry.Coord1"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_8_0.Geometry.Coord1"));
    }

    [Fact]
    public void MarchingParabolaHelpersRemainSupplementalInBothBaselines()
    {
        var assembly = typeof(FloCurves.V0_8_0.Bezier.Curve<Coord2>).Assembly;
        foreach (var name in new[] { "MarchingParabolasIterator", "DistanceSquared", "Parabola", "ParabolaIntercept" })
        {
            Assert.Null(assembly.GetType($"FloCurves.V0_3_1.Rasterize.{name}"));
            Assert.Null(assembly.GetType($"FloCurves.V0_8_0.Rasterize.{name}"));
            Assert.NotNull(assembly.GetType($"FloCurves.Supplemental.V0_3_1.Rasterize.{name}"));
            Assert.NotNull(assembly.GetType($"FloCurves.Supplemental.V0_8_0.Rasterize.{name}"));
        }
    }

    [Fact]
    public void FatLineImplementationHelpersAreNotBaselineApis()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).Assembly;

        Assert.Null(assembly.GetType("FloCurves.V0_3_1.Bezier.FatLine"));
        Assert.Null(assembly.GetType("FloCurves.V0_8_0.Bezier.FatLine"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Bezier.FatLine"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_8_0.Bezier.FatLine"));
    }

    [Fact]
    public void AllPointsIsNotExposedByThe031Baseline()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).Assembly;

        Assert.Null(typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).GetMethod("AllPoints"));
        Assert.Null(typeof(FloCurves.V0_3_1.Bezier.CurveSection<Coord2>).GetMethod("AllPoints"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Bezier.AllPointsExtensions"));
        Assert.NotNull(typeof(FloCurves.V0_8_0.Bezier.Curve<Coord2>).GetMethod("AllPoints"));
    }

    [Fact]
    public void GraphEdgeRefsKeepTheirIndicesOpaqueInBothBaselines()
    {
        foreach (var type in new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdgeRef),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphEdgeRef)
        })
        {
            Assert.Empty(type.GetConstructors(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public));
            Assert.Null(type.GetProperty("StartIndex"));
            Assert.Null(type.GetProperty("EdgeIndex"));
            Assert.Null(type.GetProperty("IsReversed"));
            Assert.NotNull(type.GetMethod("Reversed"));
        }
    }

    [Fact]
    public void GraphEdgeDoesNotExposeItsStoredHandleProperty()
    {
        foreach (var type in new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdge<Coord2, int>),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphEdge<Coord2, int>)
        })
        {
            Assert.Null(type.GetProperty("EdgeRef"));
            Assert.Contains(type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static),
                method => method.Name == "op_Explicit" && method.ReturnType.Name == "GraphEdgeRef");
        }
    }

    [Fact]
    public void GraphEdgeHandleReversalConvenienceIsSupplementalIn031()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Path.GraphPath<Coord2, int>).Assembly;
        var graphEdgeType = typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdge<Coord2, int>);

        Assert.Null(graphEdgeType.GetMethod("Reversed"));
        Assert.NotNull(assembly.GetType("FloCurves.Supplemental.V0_3_1.Bezier.Path.GraphEdgeExtensions"));
        Assert.NotNull(typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdgeRef).GetMethod("Reversed"));
    }

    [Fact]
    public void EdgeCollisionCountIsOnlyExposedByThe080Baseline()
    {
        Assert.Null(typeof(FloCurves.V0_3_1.Bezier.Path.GraphPathRayCasting)
            .GetMethod("EdgeCollisionCount"));
        Assert.NotNull(typeof(FloCurves.V0_8_0.Bezier.Path.GraphPathRayCasting)
            .GetMethod("EdgeCollisionCount"));
    }

    [Fact]
    public void CurveAndSectionConversionsUseTheBaselineFactoryRatherThanPublicToCurveHelpers()
    {
        var types = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdge<Coord2, int>),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphEdge<Coord2, int>),
            typeof(FloCurves.V0_3_1.Bezier.CurveSection<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.CurveSection<FloCurves.V0_3_1.Bezier.Curve<Coord2>, Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.CurveSection<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.CurveSection<FloCurves.V0_8_0.Bezier.Curve<Coord2>, Coord2>)
        };

        foreach (var type in types)
            Assert.Null(type.GetMethod("ToCurve"));
    }

    [Fact]
    public void GraphPathTypesKeepUnboundedLabelParametersInBothBaselines()
    {
        var types = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphPath<Coord2, int>).GetGenericTypeDefinition(),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphPath<Coord2, int>).GetGenericTypeDefinition(),
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphEdge<Coord2, int>).GetGenericTypeDefinition(),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphEdge<Coord2, int>).GetGenericTypeDefinition(),
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphPathCollisionResult<Coord2, int>).GetGenericTypeDefinition(),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphPathCollisionResult<Coord2, int>).GetGenericTypeDefinition()
        };

        foreach (var type in types)
        {
            var label = type.GetGenericArguments()[1];
            Assert.False((label.GenericParameterAttributes &
                System.Reflection.GenericParameterAttributes.NotNullableValueTypeConstraint) != 0,
                $"{type.FullName} should not impose a type-level label bound absent from Rust GraphPath.");
        }
    }

    [Fact]
    public void CoordinateContractsRequireValueTypesToMatchRustCopy()
    {
        var types = new[]
        {
            typeof(FloCurves.Geometry.ICoordinate<FloCurves.Coord2>).GetGenericTypeDefinition(),
            typeof(FloCurves.Geometry.ICoordinate2D<FloCurves.Coord2>).GetGenericTypeDefinition(),
            typeof(FloCurves.Geometry.ICoordinate3D<FloCurves.Supplemental.V0_3_1.Geometry.Coord3>).GetGenericTypeDefinition(),
            typeof(FloCurves.Geometry.ICoordinate3D<FloCurves.V0_8_0.Geometry.Coord3>).GetGenericTypeDefinition()
        };

        foreach (var type in types)
        {
            var coordinate = type.GetGenericArguments()[0];
            Assert.True((coordinate.GenericParameterAttributes &
                System.Reflection.GenericParameterAttributes.NotNullableValueTypeConstraint) != 0,
                $"{type.FullName} must require a value-type coordinate to match Rust Copy.");
        }
    }

    [Fact]
    public void CircleAndCircularArcRetainRustCopyValueSemanticsInBothBaselines()
    {
        Assert.True(typeof(FloCurves.V0_3_1.Arc.Circle<Coord2>).IsValueType);
        Assert.True(typeof(FloCurves.V0_3_1.Arc.CircularArc<Coord2>).IsValueType);
        Assert.True(typeof(FloCurves.V0_8_0.Arc.Circle<Coord2>).IsValueType);
        Assert.True(typeof(FloCurves.V0_8_0.Arc.CircularArc<Coord2>).IsValueType);

        var original031 = new FloCurves.V0_3_1.Arc.Circle<Coord2>(new Coord2(2d, 3d), 4d);
        var copy031 = original031;
        copy031.Center = new Coord2(7d, 9d);
        copy031.Radius = 8d;
        Assert.Equal(new Coord2(2d, 3d), original031.Center);
        Assert.Equal(new Coord2(7d, 9d), copy031.Center);
        Assert.Equal(4d, original031.Radius);
        Assert.Equal(8d, copy031.Radius);

        var original080 = new FloCurves.V0_8_0.Arc.Circle<Coord2>(new Coord2(2d, 3d), 4d);
        var copy080 = original080;
        copy080.Center = new Coord2(7d, 9d);
        copy080.Radius = 8d;
        Assert.Equal(new Coord2(2d, 3d), original080.Center);
        Assert.Equal(new Coord2(7d, 9d), copy080.Center);
        Assert.Equal(4d, original080.Radius);
        Assert.Equal(8d, copy080.Radius);
    }

    [Fact]
    public void CurvesRetainRustCopyValueSemanticsInBothBaselines()
    {
        Assert.True(typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).IsValueType);
        Assert.True(typeof(FloCurves.V0_8_0.Bezier.Curve<Coord2>).IsValueType);

        var original031 = FloCurves.V0_3_1.Bezier.Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d), (new Coord2(1d, 2d), new Coord2(3d, 4d)), new Coord2(5d, 6d));
        var copy031 = original031;
        copy031.StartPoint = new Coord2(10d, 20d);
        Assert.Equal(new Coord2(0d, 0d), original031.StartPoint);

        var original080 = FloCurves.V0_8_0.Bezier.Curve<Coord2>.FromPoints(
            new Coord2(0d, 0d), (new Coord2(1d, 2d), new Coord2(3d, 4d)), new Coord2(5d, 6d));
        var copy080 = original080;
        copy080.StartPoint = new Coord2(10d, 20d);
        Assert.Equal(new Coord2(0d, 0d), original080.StartPoint);
    }

    [Fact]
    public void CircularDistanceFieldRetainsRustCopyValueKindIn080Baseline()
    {
        var fieldType = typeof(FloCurves.V0_8_0.Vectorize.CircularDistanceField);
        Assert.True(fieldType.IsValueType);
        Assert.Contains(fieldType.GetCustomAttributesData(), attribute =>
            attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");

        foreach (var propertyName in new[] { "Radius", "CenterX", "CenterY" })
            Assert.Null(fieldType.GetProperty(propertyName, System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
    }

    [Fact]
    public void SubdivisionOffsetOptionsRetainRustCopyValueSemanticsIn080Baseline()
    {
        var optionsType = typeof(FloCurves.V0_8_0.Bezier.SubdivisionOffsetOptions);
        Assert.True(optionsType.IsValueType);
        Assert.Contains(optionsType.GetCustomAttributesData(), attribute =>
            attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
        Assert.Null(optionsType.GetMethod("Deconstruct", System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly));
        Assert.Null(optionsType.GetMethod("op_Equality", System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly));
        Assert.DoesNotContain(optionsType.GetInterfaces(), implemented => implemented.IsGenericType
            && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
        foreach (var propertyName in new[] { "InitialSubdivisions", "MinDistance", "MaxDistance", "MaxError" })
            Assert.Null(optionsType.GetProperty(propertyName, System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));

        var original = new FloCurves.V0_8_0.Bezier.SubdivisionOffsetOptions();
        var modified = original.WithMaxError(2d);
        Assert.Equal(1d, original.MaxError);
        Assert.Equal(2d, modified.MaxError);

        var zeroValue = default(FloCurves.V0_8_0.Bezier.SubdivisionOffsetOptions);
        Assert.Equal((nuint)3, optionsType.GetProperty("InitialSubdivisions", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroValue));
        Assert.Equal(0.1d, optionsType.GetProperty("MinDistance", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroValue));
        Assert.Equal(30d, optionsType.GetProperty("MaxDistance", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroValue));
        Assert.Equal(1d, optionsType.GetProperty("MaxError", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroValue));
        Assert.Equal(30d, zeroValue.WithMinDistance(0.25d).MaxDistance);
    }

    [Fact]
    public void FillAndStrokeOptionsRetainRustCopyValueSemanticsIn080Baseline()
    {
        var fillType = typeof(FloCurves.V0_8_0.Bezier.Path.FillSettings);
        var strokeType = typeof(FloCurves.V0_8_0.Bezier.Path.StrokeOptions);
        Assert.True(fillType.IsValueType);
        Assert.True(strokeType.IsValueType);
        Assert.Contains(fillType.GetCustomAttributesData(), attribute =>
            attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
        Assert.Contains(strokeType.GetCustomAttributesData(), attribute =>
            attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");

        foreach (var (type, propertyNames) in new[]
        {
            (fillType, new[] { "Step", "FitError", "MinGap" }),
            (strokeType, new[] { "Accuracy", "MinSampleDistance", "Join", "StartCap", "EndCap", "RemoveInteriorPoints" })
        })
        foreach (var propertyName in propertyNames)
            Assert.Null(type.GetProperty(propertyName, System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));

        var fill = new FloCurves.V0_8_0.Bezier.Path.FillSettings();
        var adjustedFill = fill.WithStep(1d);
        Assert.Equal(2d, fill.Step);
        Assert.Equal(1d, adjustedFill.Step);

        var stroke = new FloCurves.V0_8_0.Bezier.Path.StrokeOptions();
        var adjustedStroke = stroke.WithAccuracy(0.25d);
        Assert.Equal(0.1d, stroke.Accuracy);
        Assert.Equal(0.25d, adjustedStroke.Accuracy);

        var zeroStroke = default(FloCurves.V0_8_0.Bezier.Path.StrokeOptions);
        Assert.Equal(stroke, zeroStroke);
        Assert.Equal(0.1d, strokeType.GetProperty("Accuracy", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroStroke));
        Assert.Equal(FloCurves.V0_8_0.Bezier.Path.LineJoin.Bevel, strokeType.GetProperty("Join",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(zeroStroke));
    }

    [Fact]
    public void ContourFromDistanceFieldRetainsRustCopyValueKindIn080Baseline()
    {
        var wrapperType = typeof(FloCurves.V0_8_0.Vectorize.ContourFromDistanceField<
            FloCurves.V0_8_0.Vectorize.F32SampledDistanceField>);
        Assert.True(wrapperType.IsValueType);

        var originalField = new FloCurves.V0_8_0.Vectorize.F32SampledDistanceField(
            new FloCurves.V0_8_0.Vectorize.ContourSize(1, 1), [1f]);
        var replacementField = new FloCurves.V0_8_0.Vectorize.F32SampledDistanceField(
            new FloCurves.V0_8_0.Vectorize.ContourSize(1, 1), [2f]);
        var original = new FloCurves.V0_8_0.Vectorize.ContourFromDistanceField<
            FloCurves.V0_8_0.Vectorize.F32SampledDistanceField>(originalField);
        var copy = original;
        copy.DistanceField = replacementField;
        Assert.Equal(originalField, original.DistanceField);
        Assert.Equal(replacementField, copy.DistanceField);
    }

    [Fact]
    public void DerivedFloatingPointEqualityUsesRustIeeeComparisonSemantics()
    {
        var nanPoint = new Coord2(double.NaN, 1d);
        Assert.False(nanPoint.Equals(nanPoint));

        var nanBounds = FloCurves.Geometry.Bounds<Coord2>.FromMinMax(nanPoint, new Coord2(2d, 3d));
        Assert.False(nanBounds.Equals(nanBounds));

        var nanLine = new FloCurves.V0_8_0.Line.LineCoefficients(double.NaN, 1d, 2d);
        Assert.False(nanLine.Equals(nanLine));

        var nanFill = new FloCurves.V0_8_0.Bezier.Path.FillSettings().WithMinGap(double.NaN);
        Assert.False(nanFill.Equals(nanFill));

        var nanStroke = new FloCurves.V0_8_0.Bezier.Path.StrokeOptions().WithAccuracy(double.NaN);
        Assert.False(nanStroke.Equals(nanStroke));
    }

    [Fact]
    public void PathLabelsMatchMutableCopyFieldsWithoutGeneratedEqualitySurface()
    {
        var pathLabelTypes = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.PathLabel),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathLabel)
        };

        foreach (var type in pathLabelTypes)
        {
            Assert.True(type.IsValueType);
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
        }

        var label031 = new FloCurves.V0_3_1.Bezier.Path.PathLabel(1,
            FloCurves.V0_3_1.Bezier.Path.PathDirection.Clockwise);
        var copy031 = label031;
        copy031.Number = 3;
        copy031.Direction = FloCurves.V0_3_1.Bezier.Path.PathDirection.Anticlockwise;
        Assert.Equal(1u, label031.Number);
        Assert.Equal(FloCurves.V0_3_1.Bezier.Path.PathDirection.Clockwise, label031.Direction);

        var label080 = new FloCurves.V0_8_0.Bezier.Path.PathLabel(2);
        var copy080 = label080;
        copy080.Number = 4;
        Assert.Equal(2u, label080.Number);
    }

    [Fact]
    public void CollisionResultsExposeRustCloneWithoutRecordEqualityOrDeconstruction()
    {
        var resultTypes = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.GraphPathCollisionResult<Coord2, int>),
            typeof(FloCurves.V0_8_0.Bezier.Path.GraphPathCollisionResult<Coord2, int>)
        };

        foreach (var type in resultTypes)
        {
            Assert.True(type.IsClass);
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
            Assert.Equal(type, type.GetMethod("Clone", Type.EmptyTypes)?.ReturnType);
            Assert.Null(type.GetProperty("Graph")?.SetMethod);
            Assert.Null(type.GetProperty("HadCollisions")?.SetMethod);
        }
    }

    [Fact]
    public void PathCombineVariantsExposeRustCloneWithoutRecordEqualityOrDeconstruction()
    {
        var types = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombine<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombinePaths<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombineRemoveInterior<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombineAdd<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombineSubtract<Coord2>),
            typeof(FloCurves.V0_3_1.Bezier.Path.PathCombineIntersect<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombine<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombinePaths<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombineRemoveInterior<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombineAdd<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombineSubtract<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCombineIntersect<Coord2>)
        };

        foreach (var type in types)
        {
            Assert.True(type.IsClass);
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetMethods(System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly), method =>
                method.Name is nameof(object.Equals) or nameof(object.GetHashCode));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
        }

        var path031 = FloCurves.V0_3_1.Bezier.Path.BezierPath<Coord2>.FromPoints(
            new Coord2(1d, 2d), [new FloCurves.V0_3_1.Bezier.Path.PathSegment<Coord2>(new(3d, 4d), new(5d, 6d), new(7d, 8d))]);
        var expression031 = new FloCurves.V0_3_1.Bezier.Path.PathCombineAdd<Coord2>([
            new FloCurves.V0_3_1.Bezier.Path.PathCombinePaths<Coord2>([path031])]);
        var cloned031 = expression031.Clone();
        Assert.NotSame(expression031, cloned031);
        Assert.NotSame(expression031.Operations, cloned031.Operations);
        var clonedPath031 = Assert.IsType<FloCurves.V0_3_1.Bezier.Path.PathCombinePaths<Coord2>>(Assert.Single(cloned031.Operations));
        Assert.NotSame(path031, Assert.Single(clonedPath031.Paths));

        var path080 = FloCurves.V0_8_0.Bezier.Path.BezierPath<Coord2>.FromPoints(
            new Coord2(1d, 2d), [new FloCurves.V0_8_0.Bezier.Path.PathSegment<Coord2>(new(3d, 4d), new(5d, 6d), new(7d, 8d))]);
        var expression080 = new FloCurves.V0_8_0.Bezier.Path.PathCombineAdd<Coord2>([
            new FloCurves.V0_8_0.Bezier.Path.PathCombinePaths<Coord2>([path080])]);
        var cloned080 = expression080.Clone();
        Assert.NotSame(expression080, cloned080);
        Assert.NotSame(expression080.Operations, cloned080.Operations);
        var clonedPath080 = Assert.IsType<FloCurves.V0_8_0.Bezier.Path.PathCombinePaths<Coord2>>(Assert.Single(cloned080.Operations));
        Assert.NotSame(path080, Assert.Single(clonedPath080.Paths));
    }

    [Fact]
    public void PathCutAndFullIntersectionResultsMatchRustCloneAndEqualitySurfaces()
    {
        var pathType080 = typeof(FloCurves.V0_8_0.Bezier.Path.BezierPath<Coord2>);
        var resultTypes = new[]
        {
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCutResult<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathFullIntersectionResult<Coord2>),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathCutResult<,>).MakeGenericType(pathType080, typeof(Coord2)),
            typeof(FloCurves.V0_8_0.Bezier.Path.PathFullIntersectionResult<,>).MakeGenericType(pathType080, typeof(Coord2))
        };

        foreach (var type in resultTypes)
        {
            Assert.True(type.IsClass);
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetMethods(System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly), method =>
                method.Name is nameof(object.Equals) or nameof(object.GetHashCode));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
        }

        foreach (var type in resultTypes)
        foreach (var propertyName in new[] { "InteriorPath", "ExteriorPath", "IntersectingPath", "ExteriorPath1", "ExteriorPath2" })
        {
            var property = type.GetProperty(propertyName, System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance);
            if (property is not null) Assert.True(property.SetMethod?.IsPublic);
        }

        Assert.Null(resultTypes[0].GetMethod("Clone", Type.EmptyTypes));
        Assert.Equal(resultTypes[1], resultTypes[1].GetMethod("Clone", Type.EmptyTypes)?.ReturnType);
        Assert.Null(resultTypes[2].GetMethod("Clone", Type.EmptyTypes));
        Assert.Equal(resultTypes[3], resultTypes[3].GetMethod("Clone", Type.EmptyTypes)?.ReturnType);

        var path080 = FloCurves.V0_8_0.Bezier.Path.BezierPath<Coord2>.FromPoints(
            new Coord2(1d, 2d), [new FloCurves.V0_8_0.Bezier.Path.PathSegment<Coord2>(new(3d, 4d), new(5d, 6d), new(7d, 8d))]);
        var result = new FloCurves.V0_8_0.Bezier.Path.PathFullIntersectionResult<Coord2>([path080], [path080], [path080]);
        var clone = result.Clone();
        Assert.NotSame(result, clone);
        Assert.NotSame(result.IntersectingPath, clone.IntersectingPath);
        Assert.NotSame(path080, Assert.Single(clone.IntersectingPath));
        Assert.NotSame(path080, Assert.Single(clone.ExteriorPath1));
        Assert.NotSame(path080, Assert.Single(clone.ExteriorPath2));
    }

    [Fact]
    public void OptionalValueAdaptersExposeOnlySomeAndNoneWithoutRecordEquality()
    {
        var optionTypes = new[]
        {
            typeof(FloCurves.V0_3_1.Bezier.Path.OptionalValue<int>),
            typeof(FloCurves.V0_8_0.Bezier.Path.OptionalValue<int>)
        };

        foreach (var type in optionTypes)
        {
            Assert.True(type.IsValueType);
            Assert.Contains(type.GetCustomAttributesData(), attribute =>
                attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
            Assert.Null(type.GetConstructor([typeof(bool), typeof(int)]));
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
            Assert.NotNull(type.GetProperty("HasValue", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
            Assert.NotNull(type.GetProperty("Value", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance));
            Assert.NotNull(type.GetProperty("None", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static));
            Assert.NotNull(type.GetMethod("Some", System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Static));
        }

        var none031 = FloCurves.V0_3_1.Bezier.Path.OptionalValue<int>.None;
        var some031 = FloCurves.V0_3_1.Bezier.Path.OptionalValue<int>.Some(7);
        var none080 = FloCurves.V0_8_0.Bezier.Path.OptionalValue<int>.None;
        var some080 = FloCurves.V0_8_0.Bezier.Path.OptionalValue<int>.Some(7);
        Assert.False(none031.HasValue);
        Assert.True(some031.HasValue);
        Assert.Equal(7, some031.Value);
        Assert.False(none080.HasValue);
        Assert.True(some080.HasValue);
        Assert.Equal(7, some080.Value);
    }

    [Fact]
    public void V080ContourCellAndEdgeKeepRawPayloadsCratePrivate()
    {
        var assembly = typeof(FloCurves.V0_8_0.Vectorize.ContourCell).Assembly;
        var cellType = typeof(FloCurves.V0_8_0.Vectorize.ContourCell);
        var edgeType = typeof(FloCurves.V0_8_0.Vectorize.ContourEdge);
        var instance = System.Reflection.BindingFlags.Instance;
        var publicMembers = System.Reflection.BindingFlags.Public | instance;
        var nonPublicMembers = System.Reflection.BindingFlags.NonPublic | instance;

        Assert.Null(cellType.GetConstructor([typeof(byte)]));
        Assert.NotNull(cellType.GetConstructor(nonPublicMembers, null, [typeof(byte)], null));
        Assert.Null(cellType.GetProperty("Value", publicMembers));
        Assert.NotNull(cellType.GetProperty("Value", nonPublicMembers));
        Assert.NotNull(cellType.GetMethod("FromCorners", System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Static));

        Assert.Null(edgeType.GetConstructor([typeof(int)]));
        Assert.NotNull(edgeType.GetConstructor(nonPublicMembers, null, [typeof(nuint)], null));
        Assert.Null(edgeType.GetProperty("Value", publicMembers));
        Assert.NotNull(edgeType.GetProperty("Value", nonPublicMembers));
        Assert.Null(edgeType.GetMethod("AtCoordinates", System.Reflection.BindingFlags.Public
            | System.Reflection.BindingFlags.Static));
        Assert.True(assembly.GetType("FloCurves.V0_8_0.Vectorize.ContourEdgeSide")?.IsNotPublic);
    }

    [Fact]
    public void V031FillOptionsMatchThePinnedNameDefaultsAndCopyContract()
    {
        var assembly = typeof(FloCurves.V0_3_1.Bezier.Curve<Coord2>).Assembly;
        Assert.Null(assembly.GetType("FloCurves.V0_3_1.Bezier.Path.FillSettings"));

        var optionsType = typeof(FloCurves.V0_3_1.Bezier.Path.FillOptions);
        Assert.True(optionsType.IsValueType);
        Assert.Contains(optionsType.GetCustomAttributesData(), attribute =>
            attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
        Assert.Null(optionsType.GetProperty("MinGap"));

        var defaults = new FloCurves.V0_3_1.Bezier.Path.FillOptions();
        var stepProperty = optionsType.GetProperty("Step", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var fitErrorProperty = optionsType.GetProperty("FitError", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.Equal(2d, stepProperty?.GetValue(defaults));
        Assert.Equal(1d, fitErrorProperty?.GetValue(defaults));
        var zeroValue = default(FloCurves.V0_3_1.Bezier.Path.FillOptions);
        Assert.Equal(defaults, zeroValue);
        Assert.Equal(2d, stepProperty?.GetValue(zeroValue));
        Assert.Equal(1d, fitErrorProperty?.GetValue(zeroValue));
        Assert.False(defaults.WithStep(double.NaN).Equals(defaults.WithStep(double.NaN)));
    }

    [Fact]
    public void V080RayCollisionMatchesMutableFieldsWithoutRecordEqualitySurface()
    {
        var collisionType = typeof(FloCurves.V0_8_0.Bezier.Path.RayCollision<Coord2, int>);
        Assert.True(collisionType.IsValueType);
        Assert.Null(collisionType.GetMethod("Deconstruct", System.Reflection.BindingFlags.Instance
            | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
        Assert.Null(collisionType.GetMethod("op_Equality", System.Reflection.BindingFlags.Static
            | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
        Assert.DoesNotContain(collisionType.GetInterfaces(), type => type.IsGenericType
            && type.GetGenericTypeDefinition() == typeof(IEquatable<>));
        Assert.True(collisionType.GetProperty(nameof(FloCurves.V0_8_0.Bezier.Path.RayCollision<Coord2, int>.Position))
            ?.SetMethod?.IsPublic);
        Assert.True(collisionType.GetProperty(nameof(FloCurves.V0_8_0.Bezier.Path.RayCollision<Coord2, int>.What))
            ?.SetMethod?.IsPublic);

        var collision = new FloCurves.V0_8_0.Bezier.Path.RayCollision<Coord2, int>(new Coord2(1d, 2d), 3)
        {
            Position = new Coord2(4d, 5d),
            What = 6
        };
        Assert.Equal(new Coord2(4d, 5d), collision.Position);
        Assert.Equal(6, collision.What);
    }

    [Fact]
    public void V080ParabolaTypesMatchMutableFieldsWithoutGeneratedEqualitySurface()
    {
        var parabolaType = typeof(FloCurves.Supplemental.V0_8_0.Rasterize.Parabola);
        var interceptType = typeof(FloCurves.Supplemental.V0_8_0.Rasterize.ParabolaIntercept);
        foreach (var type in new[] { parabolaType, interceptType })
        {
            Assert.True(type.IsValueType);
            Assert.Null(type.GetMethod("Deconstruct", System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.Null(type.GetMethod("op_Equality", System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly));
            Assert.DoesNotContain(type.GetInterfaces(), implemented => implemented.IsGenericType
                && implemented.GetGenericTypeDefinition() == typeof(IEquatable<>));
        }

        var parabola = new FloCurves.Supplemental.V0_8_0.Rasterize.Parabola(1d, 2d) { X = 3d, Y = 4d };
        Assert.Equal(3d, parabola.X);
        Assert.Equal(4d, parabola.Y);

        var intercept = new FloCurves.Supplemental.V0_8_0.Rasterize.ParabolaIntercept(5d, parabola)
        {
            InterceptXPosition = 6d,
            Parabola = new FloCurves.Supplemental.V0_8_0.Rasterize.Parabola(7d, 8d)
        };
        Assert.Equal(6d, intercept.InterceptXPosition);
        Assert.Equal(7d, intercept.Parabola.X);
        Assert.Equal(8d, intercept.Parabola.Y);
    }
}

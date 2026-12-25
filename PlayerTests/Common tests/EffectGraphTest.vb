Imports System.Globalization
Imports System.Threading
Imports System.Windows
Imports System.Windows.Media
Imports Common
Imports PlayerActions
Imports WpfResources


''' <summary>
''' The graph of the effect editors and rows: the value range, the area around the centre, the snap to 0, the
''' reference curves of a 3D panning effect and the shared time axis.
''' </summary>
<TestClass>
<TestCategory("Effect graph")>
Public Class EffectGraphTest

#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub PointsToPathConverter_Volume_SlopeFromZero()
        Dim conv As New PointsToPathConverter() With {.DefaultDuration = TimeSpan.FromMilliseconds(100)}
        Dim points = CreatePoints(0, {100, 1}, {200, 0.5})

        Dim figure = ConvertToFigure(conv, points)

        Assert.AreEqual(New Point(0, 0), figure.StartPoint)
        CollectionAssert.AreEqual(
            {New Point(100, 1), New Point(200, 0.5), New Point(200, 0.5), New Point(200, 0)},
            SegmentPoints(figure))
    End Sub


    <TestMethod>
    Public Sub PointsToPathConverter_Pan_FlatFromCentre()
        Dim conv As New PointsToPathConverter() With {
            .DefaultDuration = TimeSpan.FromMilliseconds(100), .MinimumY = -1, .HoldsFirstValue = True, .EmptyValue = 0}
        Dim points = CreatePoints(-1, {100, -1}, {200, 1})

        Dim figure = ConvertToFigure(conv, points)

        Assert.AreEqual(New Point(0, 0.5), figure.StartPoint)
        CollectionAssert.AreEqual(
            {New Point(0, 0), New Point(100, 0), New Point(200, 1), New Point(200, 1), New Point(200, 0.5)},
            SegmentPoints(figure))
    End Sub


    <TestMethod>
    Public Sub PointsToPathConverter_PanNoPoints_CentreOnly()
        Dim conv As New PointsToPathConverter() With {
            .DefaultDuration = TimeSpan.FromMilliseconds(100), .MinimumY = -1, .HoldsFirstValue = True, .EmptyValue = 0}

        Dim figure = ConvertToFigure(conv, CreatePoints(-1))

        Assert.AreEqual(0.5, figure.StartPoint.Y)
        Assert.IsTrue(SegmentPoints(figure).All(Function(pt) pt.Y = 0.5))
    End Sub


    <TestMethod>
    <DataRow(2.0, 95.0)>
    <DataRow(1.0, 45.0)>
    <DataRow(0.0, -5.0)>
    Public Sub ScaleCoordinateConverter_NoMinimum_FromZero(value As Double, expected As Double)
        Dim conv As New ScaleCoordinateConverter()
        Dim pos = conv.Convert({value, 2.0, 100.0, 10.0}, GetType(Double), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(expected, CDbl(pos), 0.000000001)
    End Sub


    <TestMethod>
    <DataRow(1.0, 95.0)>
    <DataRow(0.0, 45.0)>
    <DataRow(-1.0, -5.0)>
    Public Sub ScaleCoordinateConverter_Minimum_Ok(value As Double, expected As Double)
        Dim conv As New ScaleCoordinateConverter()
        Dim pos = conv.Convert({value, 1.0, 100.0, 10.0, -1.0}, GetType(Double), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(expected, CDbl(pos), 0.000000001)
    End Sub


    <TestMethod>
    <DataRow(0.0, 1.0)>
    <DataRow(100.0, -1.0)>
    <DataRow(-10.0, 1.0)>
    <DataRow(150.0, -1.0)>
    <DataRow(25.0, 0.5)>
    <DataRow(50.0, 0.0)>
    <DataRow(53.0, 0.0)>
    <DataRow(47.0, 0.0)>
    <DataRow(46.0, 0.08)>
    <DataRow(54.0, -0.08)>
    Public Sub PointListEditor_PanValue_SnapsToCentre(canvasY As Double, expected As Double)
        Dim value = PointListEditor.ConvertCanvasYToValue(canvasY, 100, -1, 3)

        Assert.AreEqual(expected, value, 0.000000001)
    End Sub


    <TestMethod>
    <DataRow(0.0, 1.0)>
    <DataRow(25.0, 0.75)>
    <DataRow(98.0, 0.02)>
    <DataRow(100.0, 0.0)>
    Public Sub PointListEditor_VolumeValue_NoSnap(canvasY As Double, expected As Double)
        Dim value = PointListEditor.ConvertCanvasYToValue(canvasY, 100, 0, 0)

        Assert.AreEqual(expected, value, 0.000000001)
    End Sub


    <TestMethod>
    Public Sub PointListEditor_PanNoSnapDistance_NotSnapped()
        Assert.AreEqual(0.04, PointListEditor.ConvertCanvasYToValue(48, 100, -1, 0), 0.000000001)
    End Sub


    <TestMethod>
    Public Sub PointListEditor_ToolTip_Formatted()
        Dim oldCulture = Thread.CurrentThread.CurrentCulture

        Try
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture

            Assert.AreEqual("Time 00:02.000, Y -0.50",
                            PointListEditor.FormatPointToolTip("Time {0}, Y {1:f2}", New AutomationPoint(2000, -0.5)))
            Assert.AreEqual("Time 00:04.500, volume 90 %",
                            PointListEditor.FormatPointToolTip("Time {0}, volume {1:p0}", New AutomationPoint(4500, 0.9)))
            Assert.AreEqual("Time 00:04.500, panning -45 %",
                            PointListEditor.FormatPointToolTip("Time {0}, panning {1:p0}", New AutomationPoint(4500, -0.45)))
        Finally
            Thread.CurrentThread.CurrentCulture = oldCulture
        End Try
    End Sub


    <TestMethod>
    Public Sub PointListEditor_ToolTipOverAnHour_Hours()
        Dim oldCulture = Thread.CurrentThread.CurrentCulture

        Try
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture

            Assert.AreEqual("Time 01:02:03.004, value 0.50",
                            PointListEditor.FormatPointToolTip("Time {0}, value {1:f2}", New AutomationPoint(3723004, 0.5)))
        Finally
            Thread.CurrentThread.CurrentCulture = oldCulture
        End Try
    End Sub


    <TestMethod>
    Public Sub MaxPositionConverter_OtherLists_Longest()
        Dim conv As New MaxPositionConverter() With {.DefaultMaximum = 100}
        Dim x = CreatePoints(-1, {1000, 0})
        Dim y = CreatePoints(-1, {3000, 0})
        Dim z = CreatePoints(-1)

        Dim result = conv.Convert({x, False, TimeSpan.Zero, 1.5, 1, y, z}, GetType(Double), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(4500.0, CDbl(result))
    End Sub


    <TestMethod>
    Public Sub MaxPositionConverter_VersionOnly_FirstList()
        Dim conv As New MaxPositionConverter() With {.DefaultMaximum = 100}
        Dim x = CreatePoints(-1, {1000, 0})

        Dim result = conv.Convert({x, False, TimeSpan.Zero, 1.5, 1}, GetType(Double), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(1500.0, CDbl(result))
    End Sub


    <TestMethod>
    Public Sub PointListReferenceCurves_Points_FlatEnds()
        Dim points = CreatePoints(-1, {1000, 1}, {2000, -1})

        Dim line = PointListReferenceCurves.GetCurvePoints(points, -1, 4000, 400, 100)

        CollectionAssert.AreEqual(
            {New Point(0, 0), New Point(100, 0), New Point(200, 100), New Point(400, 100)},
            line)
    End Sub


    <TestMethod>
    Public Sub PointListReferenceCurves_PointAfterEnd_CutAtEdge()
        Dim points = CreatePoints(-1, {1000, 0}, {3000, 1})

        Dim line = PointListReferenceCurves.GetCurvePoints(points, -1, 2000, 200, 100)

        CollectionAssert.AreEqual({New Point(0, 50), New Point(100, 50), New Point(200, 25)}, line)
        Assert.AreEqual(1, PointListReferenceCurves.GetDotPoints(points, -1, 2000, 200, 100).Count)
    End Sub


    <TestMethod>
    Public Sub PointListReferenceCurves_NoPoints_Nothing()
        Assert.AreEqual(0, PointListReferenceCurves.GetCurvePoints(CreatePoints(-1), -1, 2000, 200, 100).Count)
    End Sub


    <TestMethod>
    Public Sub PointListReferenceCurves_LabelMeetsOther_ShiftsLeft()
        Dim alone = PointListReferenceCurves.GetLabelPosition(50, 10, 14, 200, 100, New Double() {})
        Dim meeting = PointListReferenceCurves.GetLabelPosition(50, 10, 14, 200, 100, {40.0})
        Dim apart = PointListReferenceCurves.GetLabelPosition(50, 10, 14, 200, 100, {10.0})

        Assert.AreEqual(New Point(188, 36), alone)
        Assert.AreEqual(New Point(188 - PointListReferenceCurves.LabelShift, 36), meeting)
        Assert.AreEqual(alone, apart)
    End Sub


    <TestMethod>
    Public Sub PointListReferenceCurves_LabelAtTop_BelowLine()
        Dim pos = PointListReferenceCurves.GetLabelPosition(5, 10, 14, 200, 100, New Double() {})

        Assert.AreEqual(6.0, pos.Y)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function CreatePoints(minimumY As Single, ParamArray xy As Double()()) As AutomationPointCollection
        Dim points As New AutomationPointCollection() With {.MinimumY = minimumY}

        For Each pair In xy
            points.Add(New AutomationPoint(pair(0), CSng(pair(1))))
        Next

        Return points
    End Function


    Private Shared Function ConvertToFigure(conv As PointsToPathConverter, points As AutomationPointCollection) As PathFigure
        Dim geom = CType(conv.Convert({points, False, TimeSpan.Zero, 1.0, 0}, GetType(Geometry), Nothing,
                                      CultureInfo.InvariantCulture), PathGeometry)

        Return geom.Figures(0)
    End Function


    Private Shared Function SegmentPoints(figure As PathFigure) As List(Of Point)
        Return figure.Segments.Cast(Of LineSegment)().Select(Function(seg) seg.Point).ToList()
    End Function

#End Region

End Class

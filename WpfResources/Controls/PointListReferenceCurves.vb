Imports System.ComponentModel
Imports System.Globalization
Imports System.Windows.Media
Imports PlayerActions


''' <summary>
''' Draws up to two point lists as thin lines over an effect graph, each named by a label at its right end.
''' </summary>
''' <remarks>
''' Values run from <see cref="MinimumY"/> at the bottom to 1 at the top, time from 0 to <see cref="Duration"/>. A list
''' without points draws nothing; before its first point and after its last one the line is flat, as the effect holds
''' the value.
''' </remarks>
Public Class PointListReferenceCurves
    Inherits Control

#Region " Constants "

    ''' <summary>
    ''' How far a label moves to the left when it would meet the label of the other line.
    ''' </summary>
    Public Const LabelShift As Double = 13

#End Region


#Region " Points dependency property "

    Public Shared ReadOnly PointsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Points), GetType(AutomationPointCollection), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender, AddressOf PointListChanged))


    <Category("Common Properties"), Description("The first list of points to draw.")>
    Public Property Points As AutomationPointCollection
        Get
            Return CType(GetValue(PointsProperty), AutomationPointCollection)
        End Get
        Set(value As AutomationPointCollection)
            SetValue(PointsProperty, value)
        End Set
    End Property


    ''' <summary>
    ''' Redraw when a point of a drawn list is added, removed or moved (callback of both point lists).
    ''' </summary>
    Private Shared Sub PointListChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PointListReferenceCurves)
        Dim oldList = TryCast(args.OldValue, AutomationPointCollection)
        If oldList IsNot Nothing Then
            RemoveHandler oldList.ListChanged, AddressOf this.PointsChangedHandler
        End If

        Dim newList = TryCast(args.NewValue, AutomationPointCollection)
        If newList IsNot Nothing Then
            AddHandler newList.ListChanged, AddressOf this.PointsChangedHandler
        End If
    End Sub

#End Region


#Region " Label dependency property "

    Public Shared ReadOnly LabelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Label), GetType(String), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Common Properties"), Description("The name of the first line, drawn at its right end.")>
    Public Property Label As String
        Get
            Return CStr(GetValue(LabelProperty))
        End Get
        Set(value As String)
            SetValue(LabelProperty, value)
        End Set
    End Property

#End Region


#Region " SecondPoints dependency property "

    Public Shared ReadOnly SecondPointsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SecondPoints), GetType(AutomationPointCollection), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender, AddressOf PointListChanged))


    <Category("Common Properties"), Description("The second list of points to draw.")>
    Public Property SecondPoints As AutomationPointCollection
        Get
            Return CType(GetValue(SecondPointsProperty), AutomationPointCollection)
        End Get
        Set(value As AutomationPointCollection)
            SetValue(SecondPointsProperty, value)
        End Set
    End Property

#End Region


#Region " SecondLabel dependency property "

    Public Shared ReadOnly SecondLabelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SecondLabel), GetType(String), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Common Properties"), Description("The name of the second line, drawn at its right end.")>
    Public Property SecondLabel As String
        Get
            Return CStr(GetValue(SecondLabelProperty))
        End Get
        Set(value As String)
            SetValue(SecondLabelProperty, value)
        End Set
    End Property

#End Region


#Region " MinimumY dependency property "

    Public Shared ReadOnly MinimumYProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(MinimumY), GetType(Double), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Common Properties"), Description("The value at the bottom of the graph; the top is 1.")>
    Public Property MinimumY As Double
        Get
            Return CDbl(GetValue(MinimumYProperty))
        End Get
        Set(value As Double)
            SetValue(MinimumYProperty, value)
        End Set
    End Property

#End Region


#Region " Duration dependency property "

    Public Shared ReadOnly DurationProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Duration), GetType(Double), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Common Properties"), Description("The time at the right edge of the graph, milliseconds.")>
    Public Property Duration As Double
        Get
            Return CDbl(GetValue(DurationProperty))
        End Get
        Set(value As Double)
            SetValue(DurationProperty, value)
        End Set
    End Property

#End Region


#Region " Stroke dependency property "

    Public Shared ReadOnly StrokeProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Stroke), GetType(Brush), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Brush"), Description("The 1 px line and the dots.")>
    Public Property Stroke As Brush
        Get
            Return CType(GetValue(StrokeProperty), Brush)
        End Get
        Set(value As Brush)
            SetValue(StrokeProperty, value)
        End Set
    End Property

#End Region


#Region " OutlineBrush dependency property "

    Public Shared ReadOnly OutlineBrushProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(OutlineBrush), GetType(Brush), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Brush"), Description("The 3 px edge under the line and around the dots; none when not set.")>
    Public Property OutlineBrush As Brush
        Get
            Return CType(GetValue(OutlineBrushProperty), Brush)
        End Get
        Set(value As Brush)
            SetValue(OutlineBrushProperty, value)
        End Set
    End Property

#End Region


#Region " DotSize dependency property "

    Public Shared ReadOnly DotSizeProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(DotSize), GetType(Double), GetType(PointListReferenceCurves),
        New FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Appearance"), Description("The diameter of the dot at each point; 0 draws none.")>
    Public Property DotSize As Double
        Get
            Return CDbl(GetValue(DotSizeProperty))
        End Get
        Set(value As Double)
            SetValue(DotSizeProperty, value)
        End Set
    End Property

#End Region


#Region " Event listeners "

    Private Sub PointsChangedHandler(sender As Object, args As ListChangedEventArgs)
        InvalidateVisual()
    End Sub

#End Region


#Region " Rendering "

    Protected Overrides Sub OnRender(dc As DrawingContext)
        Dim labelTops As New List(Of Double)()
        DrawCurve(dc, Points, Label, labelTops)
        DrawCurve(dc, SecondPoints, SecondLabel, labelTops)
    End Sub


    ''' <summary>
    ''' Draw one list: the edge, the line, the dots and the label.
    ''' </summary>
    Private Sub DrawCurve(dc As DrawingContext, pointList As AutomationPointCollection, text As String, labelTops As List(Of Double))
        If pointList Is Nothing Then Return

        Dim line = GetCurvePoints(pointList, MinimumY, Duration, ActualWidth, ActualHeight)
        If line.Count = 0 Then Return

        Dim geom As New StreamGeometry()
        Using ctx = geom.Open()
            ctx.BeginFigure(line(0), False, False)
            ctx.PolyLineTo(line.Skip(1).ToList(), True, True)
        End Using

        geom.Freeze()

        Dim dots = GetDotPoints(pointList, MinimumY, Duration, ActualWidth, ActualHeight)
        Dim radius = DotSize / 2

        If OutlineBrush IsNot Nothing Then
            dc.DrawGeometry(Nothing, New Pen(OutlineBrush, 3), geom)

            If radius > 0 Then
                For Each dot In dots
                    dc.DrawEllipse(OutlineBrush, Nothing, dot, radius + 1, radius + 1)
                Next
            End If
        End If

        dc.DrawGeometry(Nothing, New Pen(Stroke, 1), geom)

        If radius > 0 Then
            For Each dot In dots
                dc.DrawEllipse(Stroke, Nothing, dot, radius, radius)
            Next
        End If

        If String.IsNullOrEmpty(text) Then Return

        Dim formatted As New FormattedText(
            text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            New Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize, Foreground,
            VisualTreeHelper.GetDpi(Me).PixelsPerDip)

        Dim origin = GetLabelPosition(
            line.Last().Y, formatted.WidthIncludingTrailingWhitespace, formatted.Height,
            ActualWidth, ActualHeight, labelTops)

        labelTops.Add(origin.Y)
        dc.DrawText(formatted, origin)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The line of a point list in pixels (y down): flat from the left edge to the first point, through the points,
    ''' flat to the right edge; a point after the end is cut at the right edge. Empty for an empty list.
    ''' </summary>
    Public Shared Function GetCurvePoints(
        pointList As IEnumerable(Of AutomationPoint), minimumY As Double, duration As Double,
        width As Double, height As Double
    ) As List(Of Point)

        Dim result As New List(Of Point)()
        Dim sorted = pointList.OrderBy(Function(p) p.X).ToList()
        If sorted.Count = 0 OrElse duration <= 0 OrElse minimumY >= 1 Then Return result

        result.Add(New Point(0, ValueToPixel(sorted(0).Y, minimumY, height)))
        Dim prev As AutomationPoint = Nothing

        For Each pt In sorted
            If pt.X > duration Then
                Dim endValue As Double = pt.Y

                If prev IsNot Nothing AndAlso pt.X > prev.X Then
                    endValue = prev.Y + (pt.Y - prev.Y) * (duration - prev.X) / (pt.X - prev.X)
                End If

                result.Add(New Point(width, ValueToPixel(endValue, minimumY, height)))
                Return result
            End If

            result.Add(New Point(pt.X / duration * width, ValueToPixel(pt.Y, minimumY, height)))
            prev = pt
        Next

        result.Add(New Point(width, ValueToPixel(sorted.Last().Y, minimumY, height)))
        Return result
    End Function


    ''' <summary>
    ''' The pixel positions (y down) of the points up to the duration.
    ''' </summary>
    Public Shared Function GetDotPoints(
        pointList As IEnumerable(Of AutomationPoint), minimumY As Double, duration As Double,
        width As Double, height As Double
    ) As List(Of Point)

        If duration <= 0 OrElse minimumY >= 1 Then Return New List(Of Point)()

        Return (
            From pt In pointList
            Where pt.X <= duration
            Select New Point(pt.X / duration * width, ValueToPixel(pt.Y, minimumY, height))
        ).ToList()
    End Function


    ''' <summary>
    ''' Where a label of the given size goes: right-aligned, above the line's right end (below it at the top edge),
    ''' and <see cref="LabelShift"/> further left for every label already placed at about the same height.
    ''' </summary>
    Public Shared Function GetLabelPosition(
        lineEndY As Double, textWidth As Double, textHeight As Double,
        width As Double, height As Double, otherTops As IEnumerable(Of Double)
    ) As Point

        Dim top = lineEndY - textHeight
        If top < 0 Then
            top = Math.Min(lineEndY + 1, Math.Max(height - textHeight, 0))
        End If

        Dim left = width - textWidth - 2
        Dim meets = otherTops.Count(Function(other) Math.Abs(other - top) < textHeight)

        Return New Point(left - meets * LabelShift, top)
    End Function

#End Region


#Region " Utility "

    Private Shared Function ValueToPixel(value As Double, minimumY As Double, height As Double) As Double
        Return (1 - (value - minimumY) / (1 - minimumY)) * height
    End Function

#End Region

End Class

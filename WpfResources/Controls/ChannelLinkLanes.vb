Imports System.ComponentModel
Imports System.Windows.Media


''' <summary>
''' The lines of a channel editor's link matrix: from each logical row to the left into a lane of its own and down to
''' its column of link cells, ending in an arrow at the lower edge of the physical header.
''' </summary>
''' <remarks>
''' Laid over the whole editor, not hit-testable. Reads the positions of the rows and the header after every layout:
''' the lanes stand over the column tagged <see cref="ChannelViewRules.LinksTag"/> of the header's grid, one per logical
''' row, in the order of the rows.
''' </remarks>
Public Class ChannelLinkLanes
    Inherits FrameworkElement

#Region " Constants "

    Private Const LineThickness As Double = 1.6


    ''' <summary>
    ''' Radius of the dot at the start of a line, next to the number of its logical row.
    ''' </summary>
    Private Const DotRadius As Double = 2.8


    ''' <summary>
    ''' Distance of the dot from the right edge of the lane column.
    ''' </summary>
    Private Const DotOffset As Double = 5


    Private Const CornerRadius As Double = 6


    Private Const ArrowHalfWidth As Double = 4.5


    Private Const ArrowLength As Double = 7


    ''' <summary>
    ''' Space between the tip of an arrow and the lower edge of the header.
    ''' </summary>
    Private Const ArrowGap As Double = 2


    ''' <summary>
    ''' Half the width of the gap a lane cuts into the frame of the environment.
    ''' </summary>
    Private Const FrameCutHalfWidth As Double = 3

#End Region


#Region " Fields "

    ''' <summary>
    ''' The positions drawn last; Nothing while there is nothing to draw.
    ''' </summary>
    Private mPositions As LanePositions


    Private mIsFollowingLayout As Boolean

#End Region


#Region " LogicalRows dependency property "

    Public Shared ReadOnly LogicalRowsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(LogicalRows), GetType(ItemsControl), GetType(ChannelLinkLanes))


    <Category("Common Properties"), Description("The list of logical rows: a lane starts at each")>
    Public Property LogicalRows As ItemsControl
        Get
            Return CType(GetValue(LogicalRowsProperty), ItemsControl)
        End Get
        Set(value As ItemsControl)
            SetValue(LogicalRowsProperty, value)
        End Set
    End Property

#End Region


#Region " Target dependency property "

    Public Shared ReadOnly TargetProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Target), GetType(FrameworkElement), GetType(ChannelLinkLanes))


    <Category("Common Properties"), Description("The header of the physical table: the lanes end at its lower edge")>
    Public Property Target As FrameworkElement
        Get
            Return CType(GetValue(TargetProperty), FrameworkElement)
        End Get
        Set(value As FrameworkElement)
            SetValue(TargetProperty, value)
        End Set
    End Property

#End Region


#Region " Stroke dependency property "

    Public Shared ReadOnly StrokeProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Stroke), GetType(Brush), GetType(ChannelLinkLanes),
        New FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Brush"), Description("Colour of the lines, dots and arrows")>
    Public Property Stroke As Brush
        Get
            Return CType(GetValue(StrokeProperty), Brush)
        End Get
        Set(value As Brush)
            SetValue(StrokeProperty, value)
        End Set
    End Property

#End Region


#Region " Background dependency property "

    Public Shared ReadOnly BackgroundProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Background), GetType(Brush), GetType(ChannelLinkLanes),
        New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.AffectsRender))


    <Category("Brush"), Description("Colour of the gaps the lanes cut into the frame of the environment")>
    Public Property Background As Brush
        Get
            Return CType(GetValue(BackgroundProperty), Brush)
        End Get
        Set(value As Brush)
            SetValue(BackgroundProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Follow the layout while in the tree, and draw at once: an element put back into the tree (a tab selected again)
    ''' is laid out before it is loaded, so no further layout pass may come.
    ''' </summary>
    Private Sub LoadedHandler() Handles Me.Loaded
        If Not mIsFollowingLayout Then
            mIsFollowingLayout = True
            AddHandler LayoutUpdated, AddressOf LayoutUpdatedHandler
        End If

        LayoutUpdatedHandler(Me, EventArgs.Empty)
    End Sub


    Private Sub UnloadedHandler() Handles Me.Unloaded
        If Not mIsFollowingLayout Then Return

        mIsFollowingLayout = False
        RemoveHandler LayoutUpdated, AddressOf LayoutUpdatedHandler
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Draw again when a row or the header has moved.
    ''' </summary>
    Private Sub LayoutUpdatedHandler(sender As Object, args As EventArgs)
        Dim positions = ReadPositions()
        If LanePositions.AreEqual(positions, mPositions) Then Return

        mPositions = positions
        InvalidateVisual()
    End Sub

#End Region


#Region " Rendering "

    Protected Overrides Sub OnRender(dc As DrawingContext)
        Dim positions = mPositions
        If positions Is Nothing OrElse Stroke Is Nothing Then Return

        If Background IsNot Nothing AndAlso Not Double.IsNaN(positions.FrameY) Then
            For Each x In positions.LaneXs
                dc.DrawRectangle(Background, Nothing,
                    New Rect(x - FrameCutHalfWidth, positions.FrameY - 1, 2 * FrameCutHalfWidth, 3))
            Next
        End If

        dc.DrawGeometry(Nothing, New Pen(Stroke, LineThickness),
            CreateLines(positions.LaneXs, positions.RowYs, positions.DotX, positions.EndY))
        dc.DrawGeometry(Stroke, Nothing,
            CreateMarks(positions.LaneXs, positions.RowYs, positions.DotX, positions.EndY))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The lines: from the dot of each row to the left into its lane, round the corner and down to its arrow.
    ''' </summary>
    ''' <param name="laneXs">The middle of each lane, in the order of the rows</param>
    ''' <param name="rowYs">The middle of each logical row</param>
    ''' <param name="dotX">Where the lines start, next to the row numbers</param>
    ''' <param name="endY">The tip of the arrows</param>
    ''' <remarks>A row too low for a line down to the arrow gets none.</remarks>
    Public Shared Function CreateLines(laneXs As IList(Of Double), rowYs As IList(Of Double), dotX As Double,
                                       endY As Double) As PathGeometry
        Dim geometry As New PathGeometry()

        For idx = 0 To Math.Min(laneXs.Count, rowYs.Count) - 1
            Dim x = laneXs(idx)
            Dim y = rowYs(idx)
            Dim radius = Math.Min(CornerRadius, Math.Max(0, dotX - x))
            Dim bottom = endY - ArrowLength
            If bottom <= y + radius Then Continue For

            Dim figure As New PathFigure() With {.StartPoint = New Point(dotX, y), .IsClosed = False, .IsFilled = False}
            figure.Segments.Add(New LineSegment(New Point(x + radius, y), True))
            figure.Segments.Add(
                New ArcSegment(New Point(x, y + radius), New Size(radius, radius), 0, False, SweepDirection.Counterclockwise, True))
            figure.Segments.Add(New LineSegment(New Point(x, bottom), True))
            geometry.Figures.Add(figure)
        Next

        Return geometry
    End Function


    ''' <summary>
    ''' The filled parts: a dot at the start of each line and an arrow at its end, pointing down.
    ''' </summary>
    ''' <remarks>Parameters as <see cref="CreateLines"/>; the same rows are left out.</remarks>
    Public Shared Function CreateMarks(laneXs As IList(Of Double), rowYs As IList(Of Double), dotX As Double,
                                       endY As Double) As GeometryGroup
        Dim group As New GeometryGroup()

        For idx = 0 To Math.Min(laneXs.Count, rowYs.Count) - 1
            Dim x = laneXs(idx)
            Dim y = rowYs(idx)
            Dim radius = Math.Min(CornerRadius, Math.Max(0, dotX - x))
            If endY - ArrowLength <= y + radius Then Continue For

            group.Children.Add(New EllipseGeometry(New Point(dotX, y), DotRadius, DotRadius))

            Dim arrow As New PathFigure() With {
                .StartPoint = New Point(x - ArrowHalfWidth, endY - ArrowLength), .IsClosed = True, .IsFilled = True
            }
            arrow.Segments.Add(New LineSegment(New Point(x + ArrowHalfWidth, endY - ArrowLength), True))
            arrow.Segments.Add(New LineSegment(New Point(x, endY), True))
            group.Children.Add(New PathGeometry({arrow}))
        Next

        Return group
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Where the rows, the lanes and the header are now, in this element's coordinates.
    ''' </summary>
    ''' <returns>Nothing when there is nothing to draw: hidden, no rows, the header or the lane column not laid out</returns>
    Private Function ReadPositions() As LanePositions
        Dim rows = LogicalRows
        Dim header = Target
        If Not IsVisible OrElse rows Is Nothing OrElse header Is Nothing OrElse Not header.IsVisible Then Return Nothing

        Dim count = rows.Items.Count
        Dim laneArea = FindLaneArea(header)
        If count = 0 OrElse laneArea Is Nothing OrElse laneArea.ActualWidth <= 0 Then Return Nothing

        Dim origin = laneArea.TranslatePoint(New Point(0, 0), Me)
        Dim laneWidth = laneArea.ActualWidth / count
        Dim rowYs(count - 1) As Double

        For idx = 0 To count - 1
            Dim row = TryCast(rows.ItemContainerGenerator.ContainerFromIndex(idx), FrameworkElement)
            If row Is Nothing Then Return Nothing

            rowYs(idx) = row.TranslatePoint(New Point(0, row.ActualHeight / 2), Me).Y
        Next

        Return New LanePositions() With {
            .LaneXs = Enumerable.Range(0, count).Select(Function(idx) origin.X + (idx + 0.5) * laneWidth).ToArray(),
            .RowYs = rowYs,
            .DotX = origin.X + laneArea.ActualWidth + laneArea.Margin.Right + DotOffset,
            .EndY = header.TranslatePoint(New Point(0, header.ActualHeight), Me).Y - ArrowGap,
            .FrameY = FindFrameY(header)
        }
    End Function


    ''' <summary>
    ''' The element in the header's column of link cells; Nothing while the column is hidden.
    ''' </summary>
    Private Shared Function FindLaneArea(header As FrameworkElement) As FrameworkElement
        Dim headerGrid = FindVisualChild(Of CustomizableGrid)(header)
        If headerGrid?.ColumnDefList Is Nothing Then Return Nothing

        Dim column = headerGrid.ColumnDefList.FindIndex(Function(def) ChannelViewRules.LinksTag.Equals(def.Tag))
        If column < 0 Then Return Nothing

        Return headerGrid.Children.OfType(Of FrameworkElement)().FirstOrDefault(
            Function(child) Grid.GetColumn(child) = column AndAlso child.IsVisible)
    End Function


    ''' <summary>
    ''' The upper line of the environment's frame, which the lanes cross on the way down; NaN without one.
    ''' </summary>
    ''' <remarks>The header is the first element in the frame, which lies the selector's top padding above it.</remarks>
    Private Function FindFrameY(header As FrameworkElement) As Double
        Dim selector = FindVisualParent(Of EnvironmentSelector)(header)
        If selector Is Nothing Then Return Double.NaN

        Return header.TranslatePoint(New Point(0, 0), Me).Y - selector.Padding.Top
    End Function

#End Region


#Region " LanePositions class "

    ''' <summary>
    ''' Where the lanes are drawn.
    ''' </summary>
    Private Class LanePositions

        Public Property LaneXs As Double()


        Public Property RowYs As Double()


        Public Property DotX As Double


        Public Property EndY As Double


        Public Property FrameY As Double


        ''' <summary>
        ''' Whether two sets of positions draw the same.
        ''' </summary>
        Public Shared Function AreEqual(a As LanePositions, b As LanePositions) As Boolean
            If a Is Nothing OrElse b Is Nothing Then Return a Is b

            Return a.LaneXs.SequenceEqual(b.LaneXs) AndAlso a.RowYs.SequenceEqual(b.RowYs) AndAlso
                a.DotX = b.DotX AndAlso a.EndY = b.EndY AndAlso a.FrameY.Equals(b.FrameY)
        End Function

    End Class

#End Region

End Class

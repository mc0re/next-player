Imports Common


Partial Public Class Room2DLayouter(Of TRef)
    Implements I2DLayouter(Of TRef)

#Region " Events "

    Public Event LayoutChanged() Implements I2DLayouter(Of TRef).LayoutChanged

#End Region


#Region " Helper class LayoutState "

    ''' <summary>
    ''' One complete layout; it is replaced as a whole and not changed once in use.
    ''' </summary>
    Private NotInheritable Class LayoutState

        Public Sub New(room As Room2D)
            Me.Room = room
        End Sub


        Public ReadOnly Property Room As Room2D


        ''' <summary>
        ''' When looking for a match, first check exact match with points.
        ''' </summary>
        Public ReadOnly Property Points As New List(Of Point2D(Of TRef))()


        ''' <summary>
        ''' When looking for a match, second check if the given point is exactly between a pair.
        ''' </summary>
        Public ReadOnly Property Segments As New List(Of LineSegment2D(Of TRef))()


        ''' <summary>
        ''' When looking for a match, finally look for a polygon.
        ''' </summary>
        Public ReadOnly Property Polygons As New List(Of Polygon2D(Of TRef))()

    End Class

#End Region


#Region " Fields "

    ''' <summary>
    ''' The current layout; player threads read it while the UI thread prepares the next one.
    ''' </summary>
    Private mLayout As New LayoutState(Nothing)

#End Region


#Region " ILayouter properties "

    Public ReadOnly Property Room As Room2D Implements I2DLayouter(Of TRef).Room
        Get
            Return mLayout.Room
        End Get
    End Property

#End Region


#Region " ILayouter API "

    ''' <remarks>The new layout replaces the old one when it is complete.</remarks>
    Public Sub PrepareLayout(room As Room2D, vertices As IEnumerable(Of Point2D(Of TRef))) Implements I2DLayouter(Of TRef).PrepareLayout
        Dim layout As New LayoutState(room)

        layout.Points.AddRange(Point2DHelper.MergePoints(vertices))

        If SingleDivider2D.IsSingle(layout.Points) Then
            SingleDivider2D.SplitSingle(room, layout.Points, layout.Polygons)

        ElseIf LinearDivider2D.AreColinear(layout.Points) Then
            LinearDivider2D.SplitLinear(room, layout.Points, layout.Segments, layout.Polygons)

        Else
            PlaneDivider2D.SplitPlanar(room, layout.Points, layout.Segments, layout.Polygons)
        End If

        mLayout = layout
    End Sub


    ''' <summary>
    ''' Retrieve a list of references to be used for the given point.
    ''' </summary>
    ''' <param name="location"></param>
    ''' <returns>0 or more references</returns>
    Public Function GetReferences(location As IPoint2D) As IReadOnlyCollection(Of TRef) Implements I2DLayouter(Of TRef).GetReferences
        Dim layout = mLayout

        ' 0. Outside the room?
        If Not layout.Room.Borders.Contains(location) Then
            Return New List(Of TRef)()
        End If

        ' 1. Check for exact point match
        Dim exact = layout.Points.Where(Function(p) Point2DHelper.IsSame(p, location)).ToList()
        If exact.Any() Then
            Return exact.Single().References
        End If

        ' 2. Check for segments
        Dim pair = layout.Segments.FirstOrDefault(Function(p) p.Contains(location))
        If pair IsNot Nothing Then
            Return pair.References
        End If

        ' 3. Check polygons; a point on a polygon's border (a room wall) belongs to it
        Dim inside = If(
            layout.Polygons.FirstOrDefault(Function(p) p.Contains(location)),
            layout.Polygons.FirstOrDefault(Function(p) IsInsideOrOnBorder(p, location)))

        If inside Is Nothing Then
            Return New TRef() {}
        Else
            Return inside.References.ToList()
        End If
    End Function

#End Region


#Region " Visualization and test API "

    Public Function GetPolygons() As IEnumerable(Of Polygon2D(Of TRef)) Implements I2DLayouter(Of TRef).GetPolygons
        Return mLayout.Polygons
    End Function


    Public Function GetContainingPolygon(location As IPoint2D) As Polygon2D(Of TRef) Implements I2DLayouter(Of TRef).GetContainingPolygon
        Return mLayout.Polygons.FirstOrDefault(Function(p) p.Contains(location))
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether the point is inside the polygon or on one of its sides.
    ''' </summary>
    ''' <remarks><see cref="Polygon2D(Of TRef).Contains"/> counts a point on a side as outside.</remarks>
    Private Shared Function IsInsideOrOnBorder(polygon As Polygon2D(Of TRef), location As IPoint2D) As Boolean
        For Each side In polygon.Sides
            Dim direction = Sign(side.Line.GetDistanceToLine(location))
            Dim expected = 0

            Select Case side.InsideDirection
                Case Line2DDirections.Left
                    expected = -1
                Case Line2DDirections.Right
                    expected = 1
            End Select

            If direction <> 0 AndAlso direction <> expected Then Return False
        Next

        Return True
    End Function

#End Region

End Class

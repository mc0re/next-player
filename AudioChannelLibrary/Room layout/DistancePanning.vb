Imports Common


''' <summary>
''' The law of 3D positioning: the gain of each output follows its distance to the source (distance-based amplitude
''' panning), at the same power over all outputs wherever the source is in the room.
''' </summary>
Public Module DistancePanning

#Region " Constants "

    ''' <summary>
    ''' The fall-off [dB per doubling of the distance] of the inverse distance law, amplitude ~ 1 / distance: a real
    ''' source in the open (6.02 dB, called 6 dB by custom).
    ''' </summary>
    ''' <remarks>
    ''' A fall-off of F dB gives amplitude ~ 1 / distance ^ (F / 6), so 6 dB is that law and 12 dB its square.
    ''' </remarks>
    Public Const FreeFieldFalloff As Double = 6


    ''' <summary>
    ''' The blur, as a part of the spread of the outputs (their mean distance from their centre).
    ''' </summary>
    ''' <remarks>
    ''' A source within about this distance of an output is heard as at that output (with four outputs at the corners
    ''' the others are 17 dB lower and more at a fall-off of 6 dB, 34 dB at 12 dB), and a source moving past an output
    ''' changes the gains without a kink.
    ''' </remarks>
    Public Const BlurFraction As Double = 0.2


    ''' <summary>
    ''' The least blur [m]: keeps the gains finite when all outputs stand at one point.
    ''' </summary>
    Public Const MinimumBlur As Double = 0.01


    ''' <summary>
    ''' The least way [m] over which the delays pass from aligned at the audience centre to spreading from the source
    ''' (<see cref="GetSourceShare"/>): it applies where the audience area reaches the outline of the outputs, and when
    ''' the outputs border no area.
    ''' </summary>
    Public Const MinimumDelayTransition As Double = 1

#End Region


#Region " API "

    ''' <summary>
    ''' The blur [m] of the given outputs: <see cref="BlurFraction"/> of their spread, at least
    ''' <see cref="MinimumBlur"/>.
    ''' </summary>
    Public Function GetBlur(outputs As IReadOnlyList(Of IPoint3D)) As Double
        If outputs.Count = 0 Then Return MinimumBlur

        Dim centre = Point3DHelper.Create(
            outputs.Average(Function(o) o.X), outputs.Average(Function(o) o.Y), outputs.Average(Function(o) o.Z))
        Dim spread = outputs.Average(Function(o) Point3DHelper.Distance(o, centre))

        Return Math.Max(MinimumBlur, BlurFraction * spread)
    End Function


    ''' <summary>
    ''' The gain of each output for a source at <paramref name="source"/>; the squares add up to 1.
    ''' </summary>
    ''' <param name="blur">Added to every distance (as a square), see <see cref="GetBlur"/></param>
    ''' <param name="falloff">dB per doubling of the distance (<see cref="Room3D.DistanceFalloff"/>)</param>
    Public Function GetGains(
        source As IPoint3D, outputs As IReadOnlyList(Of IPoint3D), blur As Double, falloff As Double
    ) As Double()

        Dim exponent = falloff / FreeFieldFalloff
        Dim weights = outputs.Select(Function(o) Math.Pow(GetBlurredDistance(source, o, blur), -exponent)).ToArray()
        Dim norm = Math.Sqrt(weights.Sum(Function(w) w * w))

        Return weights.Select(Function(w) w / norm).ToArray()
    End Function


    ''' <summary>
    ''' The level of a source outside the room against the same source at the nearest point of the room: the inverse
    ''' distance law (<see cref="FreeFieldFalloff"/>), counted from the listener; 1 inside the room.
    ''' </summary>
    ''' <remarks>
    ''' Not the room's fall-off: that one shapes how a sound spreads over the outputs, while a source outside the room
    ''' sounds like a real source farther away.
    ''' </remarks>
    ''' <param name="roomPoint">The nearest point of the room (<see cref="Room3D.LimitToRoom"/>)</param>
    ''' <param name="listener">The middle of the audience (<see cref="Room3D.GetAudienceCentre"/>)</param>
    Public Function GetOutsideFactor(
        source As IPoint3D, roomPoint As IPoint3D, listener As IPoint3D, blur As Double
    ) As Double

        Dim inside = GetBlurredDistance(roomPoint, listener, blur)
        Dim real = GetBlurredDistance(source, listener, blur)

        Return Math.Min(1, inside / real)
    End Function


    ''' <summary>
    ''' The outline of the outputs in the floor plan: the corners of their convex hull, counter-clockwise. Fewer than
    ''' three points when the outputs border no area (one output, or all in a line).
    ''' </summary>
    Public Function GetFloorOutline(outputs As IReadOnlyList(Of IPoint3D)) As IReadOnlyList(Of IPoint2D)
        Dim points = outputs.Select(Function(o) Point2DHelper.Create(o.X, o.Y)).
            OrderBy(Function(p) p.X).ThenBy(Function(p) p.Y).ToList()
        If points.Count < 3 Then Return points

        ' Andrew's monotone chain: the lower and the upper half, each without its last point (the other's first)
        Dim lower = GetHalfOutline(points)
        points.Reverse()
        Dim upper = GetHalfOutline(points)

        Return lower.Take(lower.Count - 1).Concat(upper.Take(upper.Count - 1)).ToList()
    End Function


    ''' <summary>
    ''' How far the delays follow the source rather than the audience centre (<see cref="GetDelays"/>): 0 inside the
    ''' audience area, 1 on or outside the outline of the outputs, in between by the share of the way from the
    ''' audience area to the outline. Measured in the floor plan.
    ''' </summary>
    ''' <remarks>
    ''' The share is 1 at <see cref="MinimumDelayTransition"/> from the audience area at the latest, so it stays
    ''' continuous where the audience area reaches the outline and when the outputs border no area.
    ''' </remarks>
    ''' <param name="outline">See <see cref="GetFloorOutline"/></param>
    Public Function GetSourceShare(source As IPoint3D, room As Room3D, outline As IReadOnlyList(Of IPoint2D)) As Double
        Dim dx = Math.Max(0, Math.Max(-room.AudienceLeft - source.X, source.X - room.AudienceRight))
        Dim dy = Math.Max(0, Math.Max(-room.AudienceBack - source.Y, source.Y - room.AudienceFront))
        Dim fromAudience = Math.Sqrt(dx * dx + dy * dy)
        If fromAudience <= 0 Then Return 0

        Dim toOutline = GetDepth(source, outline)

        Return fromAudience / Math.Max(fromAudience + toOutline, MinimumDelayTransition)
    End Function


    ''' <summary>
    ''' The delay of each output [ms]: aligned at the listener, spreading from the source, or a mix of the two.
    ''' </summary>
    ''' <remarks>
    ''' Aligned: the outputs arrive at the listener together. From the source: each output plays when a wave from the
    ''' source would pass it, so the output nearest to the source plays first. In both the first sound reaches the
    ''' listener at the same time: as late as the farthest output's way, or the source's own way when that is longer.
    ''' Each output's delay lies between the two by <paramref name="sourceShare"/>.
    ''' </remarks>
    ''' <param name="listener">The middle of the audience (<see cref="Room3D.GetAudienceCentre"/>)</param>
    ''' <param name="sourceShare">0 aligned, 1 from the source (<see cref="GetSourceShare"/>)</param>
    Public Function GetDelays(
        source As IPoint3D, outputs As IReadOnlyList(Of IPoint3D), listener As IPoint3D, sourceShare As Double
    ) As Single()

        If outputs.Count = 0 Then Return {}

        Dim toListener = outputs.Select(Function(o) Point3DHelper.Distance(o, listener)).ToArray()
        Dim toSource = outputs.Select(Function(o) Point3DHelper.Distance(o, source)).ToArray()
        Dim arrival = Math.Max(toListener.Max(), Point3DHelper.Distance(source, listener))
        Dim shortestWay = Enumerable.Range(0, outputs.Count).Min(Function(idx) toSource(idx) + toListener(idx))
        Dim delays = New Single(outputs.Count - 1) {}

        For idx = 0 To outputs.Count - 1
            Dim aligned = arrival - toListener(idx)
            Dim fromSource = arrival + toSource(idx) - shortestWay
            delays(idx) = ToMilliseconds(aligned + sourceShare * (fromSource - aligned))
        Next

        Return delays
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The time sound takes for a distance [m], in milliseconds.
    ''' </summary>
    Private Function ToMilliseconds(distance As Double) As Single
        Return CSng(distance / SpeedOfSound * MillisecondsInSecond)
    End Function


    ''' <summary>
    ''' The distance of two points with the blur added as a square: never 0.
    ''' </summary>
    Private Function GetBlurredDistance(a As IPoint3D, b As IPoint3D, blur As Double) As Double
        Dim dist = Point3DHelper.Distance(a, b)

        Return Math.Sqrt(dist * dist + blur * blur)
    End Function


    ''' <summary>
    ''' One half of the convex hull of points sorted along X: the points where the way turns left, in their order.
    ''' </summary>
    Private Function GetHalfOutline(points As IReadOnlyList(Of IPoint2D)) As List(Of IPoint2D)
        Dim half As New List(Of IPoint2D)()

        For Each p In points
            ' A point in line with the last two is not a corner: an outline of points in one line has no area
            While half.Count >= 2 AndAlso Cross(half(half.Count - 2), half(half.Count - 1), p) <= 0
                half.RemoveAt(half.Count - 1)
            End While

            half.Add(p)
        Next

        Return half
    End Function


    ''' <summary>
    ''' The cross product of a to b and a to c: positive when c lies to the left of the way from a to b.
    ''' </summary>
    Private Function Cross(a As IPoint2D, b As IPoint2D, c As IPoint2D) As Double
        Return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)
    End Function


    ''' <summary>
    ''' The distance of a point inside the outline to the outline in the floor plan; 0 on or outside it, and for an
    ''' outline without area.
    ''' </summary>
    Private Function GetDepth(p As IPoint3D, outline As IReadOnlyList(Of IPoint2D)) As Double
        If outline.Count < 3 Then Return 0

        Dim point = Point2DHelper.Create(p.X, p.Y)
        Dim depth = Double.MaxValue

        ' Inside a convex outline the nearest side is the one with the nearest line
        For idx = 0 To outline.Count - 1
            Dim a = outline(idx)
            Dim b = outline((idx + 1) Mod outline.Count)
            depth = Math.Min(depth, Cross(a, b, point) / Point2DHelper.Distance(a, b))
        Next

        Return Math.Max(0, depth)
    End Function

#End Region

End Module

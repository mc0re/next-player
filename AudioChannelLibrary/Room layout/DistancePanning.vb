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
    ''' The delay of each output [ms], to the listener: the outputs arrive there together, and a source farther from
    ''' the listener than every output arrives as late as its own way makes it.
    ''' </summary>
    ''' <param name="listener">The middle of the audience (<see cref="Room3D.GetAudienceCentre"/>)</param>
    Public Function GetDelays(
        source As IPoint3D, outputs As IReadOnlyList(Of IPoint3D), listener As IPoint3D
    ) As Single()

        If outputs.Count = 0 Then Return {}

        Dim dist = outputs.Select(Function(o) Point3DHelper.Distance(o, listener)).ToArray()
        Dim maxDist = Math.Max(dist.Max(), Point3DHelper.Distance(source, listener))

        Return dist.Select(Function(d) ToMilliseconds(maxDist - d)).ToArray()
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

#End Region

End Module

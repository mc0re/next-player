Imports Common


''' <summary>
''' Coefficients of a source placed in the room (<see cref="DistancePanning"/>): every output plays it at a gain
''' from its distance to the source and the room's <see cref="Room3D.DistanceFalloff"/>, at the same power wherever the
''' source is in the room.
''' </summary>
''' <remarks>
''' The channels of a file are points of their own, spread over <see cref="Room3D.StereoWidth"/> along X and centred
''' at the source; a mono file is one point. Each point has gains of its own; the delays are the file's, from the
''' source itself, so every output has one modifier with a coefficient per channel.
''' </remarks>
Public Class PositionCoefficientGenerator
    Implements ICoefficientGenerator

#Region " Constants "

    Private Shared ReadOnly sEmptyCollection As New ChannelModifierCollection()

#End Region


#Region " Fields "

    Private ReadOnly mModifiers As New Dictionary(Of Integer, ChannelModifierCollection)()

#End Region


#Region " Init and clean-up "

    ''' <param name="outputs">The enabled outputs, their source coefficients already scaled by their volume</param>
    ''' <param name="blur">See <see cref="DistancePanning.GetBlur"/></param>
    ''' <param name="outline">The outline of the outputs (<see cref="DistancePanning.GetFloorOutline"/>)</param>
    ''' <remarks>
    ''' The delays are aligned at the middle of the audience for a source in the audience area and spread from the
    ''' source on or outside the outline, a mix in between (<see cref="DistancePanning.GetDelays"/>). A source outside
    ''' the room (a coordinate beyond -1..1) plays as at the nearest point of the room, quieter by its longer way to the
    ''' middle of the audience (<see cref="DistancePanning.GetOutsideFactor"/>), its delays from the real source.
    ''' </remarks>
    Public Sub New(
        positionControl As IPositionRelative,
        volumeControl As ISimpleVolume,
        room As Room3D,
        outputs As IReadOnlyList(Of SourcePanningInfo(Of IPoint3D)),
        nofSourceChannels As Integer,
        blur As Double,
        outline As IReadOnlyList(Of IPoint2D)
    )
        If volumeControl.IsMuted OrElse outputs.Count = 0 Then Return

        Dim speakers = outputs.Select(Function(o) o.SpeakerPosition).ToList()
        Dim source = room.ConvertRelative(positionControl)
        Dim listener = room.GetAudienceCentre()
        Dim falloff = room.DistanceFalloff
        Dim volume = volumeControl.Volume * GetOutsideFactor(source, room.LimitToRoom(source), listener, blur)
        Dim delays = GetDelays(source, speakers, listener, GetSourceShare(source, room, outline))
        Dim coefs = outputs.Select(Function(o) New Single(o.SourceToMono.Length - 1) {}).ToList()

        ' Each channel is a point with its gains from the nearest point of the room
        For srcIdx = 0 To nofSourceChannels - 1
            Dim offset = If(nofSourceChannels = 1, 0, room.StereoWidth * (srcIdx / (nofSourceChannels - 1.0) - 0.5))
            Dim point = Point3DHelper.Create(source.X + offset, source.Y, source.Z)
            Dim gains = GetGains(room.LimitToRoom(point), speakers, blur, falloff)

            For outIdx = 0 To outputs.Count - 1
                If srcIdx < coefs(outIdx).Length Then
                    coefs(outIdx)(srcIdx) = CSng(volume * gains(outIdx) * outputs(outIdx).SourceToMono(srcIdx))
                End If
            Next
        Next

        ' The channels share the delays of the file's centre: a sound alike on all of them adds up without a comb.
        ' The reflections should be added as modifiers of their own.
        For outIdx = 0 To outputs.Count - 1
            Dim out = outputs(outIdx)

            mModifiers.Add(out.PhysicalNr,
                New ChannelModifierCollection From {New ChannelModifier(delays(outIdx) + out.Delay, coefs(outIdx))})
        Next
    End Sub

#End Region


#Region " ICoefficientGenerator implementation "

    Public Function Generate(phChNr As Integer) As ChannelModifierCollection Implements ICoefficientGenerator.Generate
        Dim mc As ChannelModifierCollection = Nothing

        If mModifiers.TryGetValue(phChNr, mc) Then
            Return mc
        End If

        Return sEmptyCollection
    End Function

#End Region

End Class

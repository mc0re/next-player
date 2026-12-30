Imports Common
Imports RoomDivisionLibrary


Public Class PositionCoefficientGeneratorFactory
    Implements ICoefficientGeneratorFactory

#Region " Fields "

    ''' <summary>
    ''' Holds the room of the logical channel.
    ''' </summary>
    Private ReadOnly mLayouter As I3DLayouter(Of AudioPhysicalChannel)


    ''' <summary>
    ''' The enabled outputs of the logical channel, with their positions and source coefficients.
    ''' </summary>
    Private ReadOnly mOutputs As New List(Of SourcePanningInfo(Of IPoint3D))()


    ''' <summary>
    ''' The blur of the distances to the outputs [m] (<see cref="DistancePanning.GetBlur"/>).
    ''' </summary>
    Private ReadOnly mBlur As Double


    ''' <summary>
    ''' The outline of the outputs in the floor plan (<see cref="DistancePanning.GetFloorOutline"/>).
    ''' </summary>
    Private ReadOnly mOutline As IReadOnlyList(Of IPoint2D)


    Private ReadOnly mNofSourceChannels As Integer

#End Region


#Region " Init and clean-up "

    Public Sub New(logicalChNr As Integer, audioConfig As IAudioEnvironmentStorage, nofSourceChannels As Integer)
        mLayouter = audioConfig.GetLayouter(logicalChNr)
        mNofSourceChannels = nofSourceChannels

        Dim links = audioConfig.GetLinks(logicalChNr)
        Dim enabled = links.Where(Function(l) l.Link.IsEnabled)

        For Each lnk In enabled
            Dim info = CreatePositionInfo(nofSourceChannels, lnk)
            If info.IsEnabled Then mOutputs.Add(info)
        Next

        Dim speakers = mOutputs.Select(Function(o) o.SpeakerPosition).ToList()
        mBlur = GetBlur(speakers)
        mOutline = GetFloorOutline(speakers)
    End Sub

#End Region


#Region " ICoefficientGeneratorFactory implementation "

    Public Function Create(playback As AudioPlaybackInfo) As ICoefficientGenerator Implements ICoefficientGeneratorFactory.Create
        Return New PositionCoefficientGenerator(
            playback, playback, mLayouter.Room, mOutputs, mNofSourceChannels, mBlur, mOutline)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The output of a link: its position, and every source channel its link maps at the same share.
    ''' </summary>
    ''' <remarks>
    ''' In 3D the channels of a file are points of their own, so the link's panning (which part of the image the output
    ''' takes) does not apply. Each channel the link ticks gets the share of constant power among the ticked ones
    ''' (0.7071 for both channels of a stereo file, 1 for one tick): the mono mix a link at panning 0 makes.
    ''' </remarks>
    Private Shared Function CreatePositionInfo(
        nofSourceChannels As Integer, lnk As LinkResult(Of AudioChannelLink, AudioPhysicalChannel)
    ) As SourcePanningInfo(Of IPoint3D)

        Dim info = CreatePanningInfo(nofSourceChannels, lnk, Point3DHelper.Create(lnk.Physical))
        If Not info.IsEnabled Then Return info

        Dim share = CSng(1 / Math.Sqrt(info.EnabledMap.EnabledCount))
        info.SourceToMono = MultiplyCoef(info.EnabledMap, GetOutputVolume(lnk.Link, lnk.Physical) * share)

        Return info
    End Function

#End Region

End Class

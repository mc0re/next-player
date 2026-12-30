Imports Common


''' <summary>
''' Get the proper coefficient generator for the given logical channel
''' based on the panning model.
''' </summary>
Public Class PanningCoefficientGeneratorFactory
    Implements ICoefficientGeneratorFactory

#Region " Fields "

    ''' <summary>
    ''' Keep the precalculated coefficients for all physical channels.
    ''' </summary>
    Private ReadOnly mDestInfo As New List(Of SourcePanningInfo(Of Single))()

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Prepare whatever we can to speed up further calculations.
    ''' </summary>
    ''' <remarks>
    ''' The outputs that play the file span the range of X (<see cref="GetOutputPlace"/>); a disabled output or a link
    ''' without ticks for the file's channels does not.
    ''' </remarks>
    Public Sub New(logicalChNr As Integer, audioConfig As IAudioEnvironmentStorage, nofSourceChannels As Integer)
        Dim enabled = audioConfig.GetLinks(logicalChNr).Where(Function(l) l.Link.IsEnabled).ToList()
        Dim infos = enabled.Select(Function(l) CreatePanningInfo(nofSourceChannels, l, 0F)).ToList()

        Dim xList = (From idx In Enumerable.Range(0, enabled.Count)
                     Where infos(idx).IsEnabled
                     Select enabled(idx).Physical.X).ToList()

        For idx = 0 To enabled.Count - 1
            infos(idx).SpeakerPosition = GetOutputPlace(enabled(idx).Physical.X, xList)
        Next

        mDestInfo.AddRange(infos)
    End Sub

#End Region


#Region " ICoefficientGenerator implementation "

    ''' <inheritdoc/>
    Public Function Create(playback As AudioPlaybackInfo) As ICoefficientGenerator Implements ICoefficientGeneratorFactory.Create
        Return New PanningCoefficientGenerator(playback, playback, mDestInfo)
    End Function

#End Region

End Class

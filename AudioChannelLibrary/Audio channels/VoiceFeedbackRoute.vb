Imports Common


''' <summary>
''' Whether the voice feedback can be heard in an environment, and the notice of the message list when it cannot.
''' </summary>
Public NotInheritable Class VoiceFeedbackRoute

#Region " API "

    ''' <summary>
    ''' Whether the voice feedback on the given channel can be heard, or why not.
    ''' </summary>
    ''' <param name="logical">The logical channels of the playlist</param>
    ''' <param name="storage">The outputs and links of the environment</param>
    ''' <param name="channelNo">The feedback channel; 0 = none chosen</param>
    Public Shared Function Check(
        logical As IEnumerable(Of AudioLogicalChannel), storage As IAudioEnvironmentStorage, channelNo As Integer
    ) As VoiceFeedbackRoutes
        If channelNo <= 0 Then Return VoiceFeedbackRoutes.NoChannel
        If logical Is Nothing OrElse Not logical.Any(Function(ch) ch.Channel = channelNo) Then Return VoiceFeedbackRoutes.ChannelMissing
        If GetOutputs(storage, channelNo).Count = 0 Then Return VoiceFeedbackRoutes.NoOutputs

        Return VoiceFeedbackRoutes.Plays
    End Function


    ''' <summary>
    ''' The enabled outputs the enabled links of the channel lead to.
    ''' </summary>
    Public Shared Function GetOutputs(storage As IAudioEnvironmentStorage, channelNo As Integer) As IReadOnlyList(Of AudioPhysicalChannel)
        If storage Is Nothing Then Return New List(Of AudioPhysicalChannel)()

        Return storage.GetLinks(channelNo).
            Where(Function(res) res.Link.IsEnabled AndAlso res.Physical.IsEnabled AndAlso res.Physical.AudioInterface IsNot Nothing).
            Select(Function(res) res.Physical).
            ToList()
    End Function


    ''' <summary>
    ''' The line of the message list when the voice feedback cannot be heard; Nothing when it can.
    ''' </summary>
    ''' <param name="environmentName">The name of the environment, for the text</param>
    Public Shared Function GetNotice(
        logical As IEnumerable(Of AudioLogicalChannel), storage As IAudioEnvironmentStorage, channelNo As Integer,
        environmentName As String
    ) As String
        Select Case Check(logical, storage, channelNo)
            Case VoiceFeedbackRoutes.NoChannel
                Return "Voice feedback is not spoken: no feedback channel is chosen (Settings, Voice control)."

            Case VoiceFeedbackRoutes.ChannelMissing
                Return $"Voice feedback channel {channelNo} is not in this playlist: the feedback is not spoken."

            Case VoiceFeedbackRoutes.NoOutputs
                Dim description = logical.First(Function(ch) ch.Channel = channelNo).Description
                Return $"Voice feedback channel {channelNo} '{description}' has no physical channel in environment '{environmentName}': " &
                    "the feedback is not spoken."

            Case Else
                Return Nothing
        End Select
    End Function

#End Region

End Class

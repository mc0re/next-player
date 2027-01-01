Imports System.ComponentModel
Imports System.Reflection
Imports Common


''' <summary>
''' Where the voice feedback plays in an environment: whether it can be heard, on which outputs, and the texts that say so.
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
    ''' The short text under the feedback channel: "Plays on 1 Left, 2 Right (Wave Out: Speakers)", the outputs of one
    ''' device together; or why nothing is heard.
    ''' </summary>
    Public Shared Function GetOutputsText(
        logical As IEnumerable(Of AudioLogicalChannel), storage As IAudioEnvironmentStorage, channelNo As Integer
    ) As String
        Select Case Check(logical, storage, channelNo)
            Case VoiceFeedbackRoutes.NoChannel
                Return "Not spoken: no channel chosen"

            Case VoiceFeedbackRoutes.ChannelMissing
                Return $"Not spoken: channel {channelNo} is not in this playlist"

            Case VoiceFeedbackRoutes.NoOutputs
                Return "Not spoken: no physical channel in this environment"
        End Select

        Dim devices = GetOutputs(storage, channelNo).
            GroupBy(Function(ph) DescribeDevice(ph.AudioInterface)).
            Select(Function(device) $"{JoinOutputs(device)} ({device.Key})")

        Return "Plays on " & String.Join("; ", devices)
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


#Region " Utility "

    ''' <summary>
    ''' "Wave Out: Speakers": the kind of output and its device; ", not connected" when the device is missing.
    ''' </summary>
    Private Shared Function DescribeDevice(output As AudioOutputInterfaceBase) As String
        Dim kind = If(output.GetType().GetCustomAttribute(Of DescriptionAttribute)()?.Description, output.GetType().Name)
        Dim name = output.DeviceDisplayName
        Dim text = If(String.IsNullOrEmpty(name), kind, $"{kind}: {name}")

        Return If(output.IsDeviceMissing, text & ", not connected", text)
    End Function


    ''' <summary>
    ''' "1 Left, 2 Right": number and description of each output.
    ''' </summary>
    Private Shared Function JoinOutputs(outputs As IEnumerable(Of AudioPhysicalChannel)) As String
        Return String.Join(", ", outputs.Select(Function(ph) $"{ph.Channel} {ph.Description}".Trim()))
    End Function

#End Region

End Class

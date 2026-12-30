''' <summary>
''' The sample rate and the channel count of an audio file.
''' </summary>
''' <remarks>Immutable.</remarks>
Public NotInheritable Class AudioFileFormat

#Region " Properties "

    ''' <summary>
    ''' The file's sample rate (Hz).
    ''' </summary>
    Public ReadOnly Property SampleRate As Integer


    ''' <summary>
    ''' The file's number of channels.
    ''' </summary>
    Public ReadOnly Property Channels As Integer

#End Region


#Region " Init and clean-up "

    Public Sub New(sampleRate As Integer, channels As Integer)
        Me.SampleRate = sampleRate
        Me.Channels = channels
    End Sub

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return $"{SampleRate} Hz, {Channels} channel(s)"
    End Function

#End Region

End Class

Imports NAudio.Wave


''' <summary>
''' One link of a <see cref="DeviceInput"/>: the reader of the file, the resampler (when the rates differ), and the
''' provider that writes the link's device channel.
''' </summary>
''' <remarks>Built on the caller's thread before the input is attached; afterwards used on the audio thread only.</remarks>
Friend NotInheritable Class DeviceInputPart

#Region " Properties "

    ''' <summary>
    ''' The reader of the source; Nothing for a generated source (the test tone).
    ''' </summary>
    Public Property Reader As WaveStream


    ''' <summary>
    ''' The resampler between the source and the provider; Nothing when the source has the device's rate.
    ''' </summary>
    Public Property Resampler As SincResampler


    ''' <summary>
    ''' The sample rate of the source.
    ''' </summary>
    Public Property SourceRate As Integer


    Public Property Provider As VolumeProvider


    ''' <summary>
    ''' The meter of the output the link plays on.
    ''' </summary>
    Public Property Meter As OutputLevelMeter


    ''' <summary>
    ''' The number of channels the provider writes (the output's <see cref="AudioOutputInterfaceBase.Channels"/>).
    ''' </summary>
    Public Property Channels As Integer


    ''' <summary>
    ''' Whether the provider has played its source and its delayed rest.
    ''' </summary>
    Public Property IsEnded As Boolean

#End Region

End Class

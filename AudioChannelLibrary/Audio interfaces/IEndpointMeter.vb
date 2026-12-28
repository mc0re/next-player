''' <summary>
''' The peak meter of a Windows audio endpoint.
''' </summary>
''' <remarks>Dispose releases the meter.</remarks>
Friend Interface IEndpointMeter
    Inherits IDisposable

    ''' <summary>
    ''' The number of channels the meter reports.
    ''' </summary>
    ReadOnly Property ChannelCount As Integer


    ''' <summary>
    ''' The peak of all channels in the last metering period, 0..1.
    ''' </summary>
    ''' <remarks>Throws when the endpoint is gone.</remarks>
    Function ReadMasterPeak() As Single


    ''' <summary>
    ''' The peaks of the channels in the last metering period, 0..1.
    ''' </summary>
    ''' <param name="peaks">Receives the peaks; its length is <see cref="ChannelCount"/></param>
    ''' <remarks>Throws when the endpoint is gone.</remarks>
    Sub ReadChannelPeaks(peaks As Single())

End Interface

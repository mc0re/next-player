Imports AudioChannelLibrary


''' <summary>
''' A hand-written endpoint meter: reports the values it is given, or fails like a device that is gone.
''' </summary>
Friend Class TestEndpointMeter
    Implements IEndpointMeter

    Public Property ChannelCount As Integer = 2 Implements IEndpointMeter.ChannelCount


    Public Property MasterPeak As Single


    Public Property ChannelPeaks As Single() = {0F, 0F}


    Public Property IsFailing As Boolean


    Public ReadOnly Property DisposeCount As Integer


    Public Function ReadMasterPeak() As Single Implements IEndpointMeter.ReadMasterPeak
        If IsFailing Then Throw New Runtime.InteropServices.COMException("Device invalidated", &H88890004)

        Return MasterPeak
    End Function


    Public Sub ReadChannelPeaks(peaks As Single()) Implements IEndpointMeter.ReadChannelPeaks
        If IsFailing Then Throw New Runtime.InteropServices.COMException("Device invalidated", &H88890004)

        Array.Copy(ChannelPeaks, peaks, Math.Min(peaks.Length, ChannelPeaks.Length))
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
        _DisposeCount += 1
    End Sub

End Class

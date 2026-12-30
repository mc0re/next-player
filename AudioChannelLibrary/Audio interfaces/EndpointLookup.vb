Imports System.Runtime.InteropServices
Imports NAudio.CoreAudioApi
Imports NAudio.Wave


''' <summary>
''' Finds the Windows audio endpoint behind a DirectSound or Wave Out device.
''' </summary>
''' <remarks>
''' Any thread with COM; each call asks Windows. The default device of both legacy APIs is the default render endpoint
''' of the console role.
''' </remarks>
Friend NotInheritable Class EndpointLookup

#Region " Constants "

    ''' <summary>
    ''' DRV_QUERYFUNCTIONINSTANCEID: the endpoint ID string of a Wave Out device.
    ''' </summary>
    Private Const DrvQueryFunctionInstanceId As Integer = &H811


    ''' <summary>
    ''' DRV_QUERYFUNCTIONINSTANCEIDSIZE: its size in bytes, with the terminating null.
    ''' </summary>
    Private Const DrvQueryFunctionInstanceIdSize As Integer = &H812

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The ID of the default render endpoint (console role).
    ''' </summary>
    ''' <returns>Nothing when there is no render endpoint</returns>
    Public Shared Function GetDefaultEndpointId() As String
        Using enumerator As New MMDeviceEnumerator()
            If Not enumerator.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console) Then Return Nothing

            Using device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console)
                Return device.ID
            End Using
        End Using
    End Function


    ''' <summary>
    ''' The ID of the active render endpoint of the given DirectSound device.
    ''' </summary>
    ''' <param name="deviceGuid">The DirectSound device GUID; empty = the default device</param>
    ''' <returns>Nothing when no active endpoint has that GUID</returns>
    Public Shared Function FindDirectSoundEndpointId(deviceGuid As Guid) As String
        If deviceGuid = Guid.Empty Then Return GetDefaultEndpointId()

        Using enumerator As New MMDeviceEnumerator()
            Dim endpoints =
                From d In enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
                Select New KeyValuePair(Of String, String)(d.ID, ReadEndpointGuid(d))

            Return MatchEndpointGuid(deviceGuid, endpoints.ToList())
        End Using
    End Function


    ''' <summary>
    ''' The ID of the endpoint of the given Wave Out device.
    ''' </summary>
    ''' <param name="deviceNumber">The Wave Out device number; -1 = the default device</param>
    ''' <returns>Nothing when the device is not present or Windows does not tell</returns>
    Public Shared Function FindWaveOutEndpointId(deviceNumber As Integer) As String
        If deviceNumber < 0 Then Return GetDefaultEndpointId()

        Dim size = IntPtr.Zero
        Dim result = WaveOutMessageSize(New IntPtr(deviceNumber), DrvQueryFunctionInstanceIdSize, size, IntPtr.Zero)
        If result <> 0 OrElse size.ToInt64() <= 2 Then Return Nothing

        Dim buffer = Marshal.AllocHGlobal(size)

        Try
            result = WaveOutMessageBuffer(New IntPtr(deviceNumber), DrvQueryFunctionInstanceId, buffer, size)
            If result <> 0 Then Return Nothing

            Dim id = Marshal.PtrToStringUni(buffer)
            Return If(String.IsNullOrEmpty(id), Nothing, id)

        Finally
            Marshal.FreeHGlobal(buffer)
        End Try
    End Function


    ''' <summary>
    ''' The format the Windows audio engine mixes the endpoint in (shared mode): its rate, its channels and their
    ''' speakers.
    ''' </summary>
    ''' <returns>Nothing when <paramref name="endpointId"/> is Nothing or the endpoint cannot be read</returns>
    ''' <remarks>Any thread with COM; asks Windows each time.</remarks>
    Public Shared Function GetMixFormat(endpointId As String) As WaveFormat
        If String.IsNullOrEmpty(endpointId) Then Return Nothing

        Try
            Using enumerator As New MMDeviceEnumerator()
                Using device = enumerator.GetDevice(endpointId)
                    If device.State <> DeviceState.Active Then Return Nothing

                    Using client = device.AudioClient
                        Return client.MixFormat
                    End Using
                End Using
            End Using

        Catch ex As Exception When Not Common.RepeatedErrorFilter.IsFatal(ex)
            ' Not found, removed meanwhile, or the audio service does not run
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' The speakers of the channels of an extensible format (<c>dwChannelMask</c>); 0 for any other format.
    ''' </summary>
    ''' <remarks>NAudio 2.4 does not tell the mask: it is read from the native layout (offset 20).</remarks>
    Public Shared Function GetChannelMask(format As WaveFormat) As Integer
        If TryCast(format, WaveFormatExtensible) Is Nothing Then Return 0

        Dim native = Marshal.AllocHGlobal(Marshal.SizeOf(format))

        Try
            Marshal.StructureToPtr(format, native, False)
            Return Marshal.ReadInt32(native, 20)

        Finally
            Marshal.FreeHGlobal(native)
        End Try
    End Function


    ''' <summary>
    ''' The endpoint whose DirectSound GUID (<c>PKEY_AudioEndpoint_GUID</c>, a string) is the given one.
    ''' </summary>
    ''' <param name="deviceGuid">The DirectSound device GUID</param>
    ''' <param name="endpoints">Endpoint ID and GUID string per endpoint; the GUID may be Nothing</param>
    ''' <returns>Nothing when none matches</returns>
    Friend Shared Function MatchEndpointGuid(deviceGuid As Guid, endpoints As IEnumerable(Of KeyValuePair(Of String, String))) As String
        For Each endpoint In endpoints
            Dim endpointGuid As Guid
            If Guid.TryParse(endpoint.Value, endpointGuid) AndAlso endpointGuid = deviceGuid Then Return endpoint.Key
        Next

        Return Nothing
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The DirectSound GUID string of the endpoint; Nothing when it has none.
    ''' </summary>
    Private Shared Function ReadEndpointGuid(device As MMDevice) As String
        Dim props = device.Properties
        If Not props.Contains(PropertyKeys.PKEY_AudioEndpoint_GUID) Then Return Nothing

        Return TryCast(props(PropertyKeys.PKEY_AudioEndpoint_GUID).Value, String)
    End Function

#End Region


#Region " Native methods "

    ''' <summary>
    ''' Returns 0 (MMSYSERR_NOERROR) on success.
    ''' </summary>
    <DllImport("winmm.dll", EntryPoint:="waveOutMessage")>
    Private Shared Function WaveOutMessageSize(deviceId As IntPtr, message As Integer, ByRef size As IntPtr, unused As IntPtr) As Integer
    End Function


    ''' <summary>
    ''' Returns 0 (MMSYSERR_NOERROR) on success.
    ''' </summary>
    <DllImport("winmm.dll", EntryPoint:="waveOutMessage")>
    Private Shared Function WaveOutMessageBuffer(deviceId As IntPtr, message As Integer, buffer As IntPtr, size As IntPtr) As Integer
    End Function

#End Region

End Class

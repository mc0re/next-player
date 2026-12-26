Imports System.Runtime.InteropServices


''' <summary>
''' The peak meter of a Windows render endpoint (IAudioMeterInformation), polled; no callbacks.
''' </summary>
''' <remarks>
''' Declares its own COM interfaces: NAudio's <c>MMDevice</c> never releases the meter it activates, and the meter must
''' be released when its reader closes. Every COM reference taken here is released here, once.
''' </remarks>
Friend NotInheritable Class EndpointMeter
    Implements IEndpointMeter

#Region " Constants "

    Private Shared ReadOnly MMDeviceEnumeratorClsid As New Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")


    Private Const ClsCtxAll As Integer = &H17


    Private Const DeviceStateActive As Integer = 1

#End Region


#Region " COM interfaces "

    <ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
    Private Interface IMMDeviceEnumerator

        ''' <summary>Not used; holds its place in the table.</summary>
        <PreserveSig>
        Function EnumAudioEndpoints(dataFlow As Integer, stateMask As Integer, <Out> ByRef devices As IntPtr) As Integer


        ''' <summary>Not used; holds its place in the table.</summary>
        <PreserveSig>
        Function GetDefaultAudioEndpoint(dataFlow As Integer, role As Integer, <Out> ByRef endpoint As IntPtr) As Integer


        <PreserveSig>
        Function GetDevice(<MarshalAs(UnmanagedType.LPWStr)> id As String, <Out> ByRef device As IMMDevice) As Integer

    End Interface


    <ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
    Private Interface IMMDevice

        <PreserveSig>
        Function Activate(
            ByRef iid As Guid, clsCtx As Integer, activationParams As IntPtr,
            <Out, MarshalAs(UnmanagedType.IUnknown)> ByRef iface As Object) As Integer


        ''' <summary>Not used; holds its place in the table.</summary>
        <PreserveSig>
        Function OpenPropertyStore(access As Integer, <Out> ByRef properties As IntPtr) As Integer


        ''' <summary>Not used; holds its place in the table.</summary>
        <PreserveSig>
        Function GetId(<Out> ByRef id As IntPtr) As Integer


        <PreserveSig>
        Function GetState(<Out> ByRef state As Integer) As Integer

    End Interface


    <ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)>
    Private Interface IAudioMeterInformation

        <PreserveSig>
        Function GetPeakValue(<Out> ByRef peak As Single) As Integer


        <PreserveSig>
        Function GetMeteringChannelCount(<Out> ByRef count As Integer) As Integer


        <PreserveSig>
        Function GetChannelsPeakValues(
            count As Integer, <[In], Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex:=0)> peaks As Single()) As Integer

    End Interface

#End Region


#Region " Fields "

    Private mMeter As IAudioMeterInformation

#End Region


#Region " Properties "

    Public ReadOnly Property ChannelCount As Integer Implements IEndpointMeter.ChannelCount

#End Region


#Region " Init and clean-up "

    Private Sub New(meter As IAudioMeterInformation, channelCount As Integer)
        mMeter = meter
        Me.ChannelCount = channelCount
    End Sub


    ''' <summary>
    ''' Release the meter.
    ''' </summary>
    Public Sub Dispose() Implements IDisposable.Dispose
        Dim meter = mMeter
        mMeter = Nothing
        Release(meter)
    End Sub

#End Region


#Region " IEndpointMeter implementation "

    Public Function ReadMasterPeak() As Single Implements IEndpointMeter.ReadMasterPeak
        If mMeter Is Nothing Then Throw New ObjectDisposedException(NameOf(EndpointMeter))

        Dim peak As Single
        Marshal.ThrowExceptionForHR(mMeter.GetPeakValue(peak))

        Return peak
    End Function


    Public Sub ReadChannelPeaks(peaks As Single()) Implements IEndpointMeter.ReadChannelPeaks
        If mMeter Is Nothing Then Throw New ObjectDisposedException(NameOf(EndpointMeter))

        Marshal.ThrowExceptionForHR(mMeter.GetChannelsPeakValues(peaks.Length, peaks))
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Open the peak meter of the given endpoint.
    ''' </summary>
    ''' <param name="endpointId">The endpoint ID string (<c>MMDevice.ID</c>)</param>
    ''' <returns>Nothing when the endpoint is not present and active or has no meter</returns>
    ''' <remarks>Any thread with COM; the meter is free-threaded. Throws when COM fails otherwise.</remarks>
    Public Shared Function Open(endpointId As String) As IEndpointMeter
        If String.IsNullOrEmpty(endpointId) Then Return Nothing

        Dim enumerator As IMMDeviceEnumerator = Nothing
        Dim device As IMMDevice = Nothing

        Try
            enumerator = CType(Activator.CreateInstance(Type.GetTypeFromCLSID(MMDeviceEnumeratorClsid)), IMMDeviceEnumerator)
            If enumerator.GetDevice(endpointId, device) <> 0 OrElse device Is Nothing Then Return Nothing

            Dim state As Integer
            If device.GetState(state) <> 0 OrElse state <> DeviceStateActive Then Return Nothing

            Dim meterObj As Object = Nothing
            Dim iid = GetType(IAudioMeterInformation).GUID
            If device.Activate(iid, ClsCtxAll, IntPtr.Zero, meterObj) <> 0 OrElse meterObj Is Nothing Then Return Nothing

            Dim meter = CType(meterObj, IAudioMeterInformation)
            Dim count As Integer

            If meter.GetMeteringChannelCount(count) <> 0 Then
                Release(meter)
                Return Nothing
            End If

            Return New EndpointMeter(meter, count)

        Finally
            Release(device)
            Release(enumerator)
        End Try
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Give back the one reference this class took; a runtime wrapper shared with other code stays usable.
    ''' </summary>
    Private Shared Sub Release(comObject As Object)
        If comObject IsNot Nothing AndAlso Marshal.IsComObject(comObject) Then
            Marshal.ReleaseComObject(comObject)
        End If
    End Sub

#End Region

End Class

Imports System.Threading
Imports System.Xml.Serialization
Imports Common
Imports NAudio.Wave


''' <summary>
''' This class is to overcome problems when serializing interfaces.
''' </summary>
<XmlInclude(GetType(WaveOutAudioInterface))>
<XmlInclude(GetType(DirectSoundAudioInterface))>
<XmlInclude(GetType(AsioAudioInterface))>
<XmlInclude(GetType(WasapiAudioInterface))>
<CLSCompliant(True)>
<Serializable>
Public MustInherit Class AudioOutputInterfaceBase
    Inherits PropertyChangedHelper
    Implements IAudioOutputInterface

#Region " Channels notifying property "

    Private mChannels As Integer = 2


    ''' <summary>
    ''' Supported number of channels
    ''' </summary>
    Public Property Channels As Integer
        Get
            Return mChannels
        End Get
        Set(value As Integer)
            SetField(mChannels, value, Function() Channels)
        End Set
    End Property

#End Region


#Region " IsDeviceInUse read-only notifying property "

    Private mIsDeviceInUse As Boolean


    ''' <summary>
    ''' Whether a device host (<see cref="OutputDeviceHost"/>) holds this output's device open.
    ''' </summary>
    ''' <remarks>Changes on the host's thread; not saved.</remarks>
    Public ReadOnly Property IsDeviceInUse As Boolean
        Get
            Return mIsDeviceInUse
        End Get
    End Property


    ''' <summary>
    ''' Tell the output whether a device host holds its device open.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Friend Sub SetDeviceInUse(value As Boolean)
        If mIsDeviceInUse = value Then Return

        mIsDeviceInUse = value
        RaisePropertyChanged(Function() IsDeviceInUse)
    End Sub

#End Region


#Region " DeviceSampleRate read-only notifying property "

    Private mDeviceSampleRate As Integer


    ''' <summary>
    ''' The sample rate the output's device runs at (Hz): the open stream's, else the rate it would be opened at; 0 when
    ''' it is not known or the device is missing.
    ''' </summary>
    ''' <remarks>
    ''' Not saved. Set when a device host opens the device, or opens it again at another rate (host's thread), and by
    ''' <see cref="UpdateDeviceSampleRate"/> while no host holds it.
    ''' </remarks>
    <XmlIgnore>
    Public ReadOnly Property DeviceSampleRate As Integer
        Get
            Return Volatile.Read(mDeviceSampleRate)
        End Get
    End Property


    ''' <summary>
    ''' Tell the output the rate its device runs at.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Friend Sub SetDeviceSampleRate(value As Integer)
        If Interlocked.Exchange(mDeviceSampleRate, value) = value Then Return

        RaisePropertyChanged(Function() DeviceSampleRate)
    End Sub

#End Region


#Region " DeviceDisplayName read-only notifying property "

    ''' <summary>
    ''' The name of the device the output plays to, as the device lists show it; Nothing when no device is chosen or the
    ''' name is not known.
    ''' </summary>
    ''' <remarks>Not saved. Changes on the UI thread.</remarks>
    <XmlIgnore>
    Public Overridable ReadOnly Property DeviceDisplayName As String
        Get
            Return Nothing
        End Get
    End Property

#End Region


#Region " IsDeviceMissing read-only notifying property "

    ''' <summary>
    ''' Whether the saved device is not connected now: the output plays silently (<see cref="SilentWavePlayer"/>) until it
    ''' is back.
    ''' </summary>
    ''' <remarks>Not saved. Changes on the UI thread (<see cref="CheckDevice"/>); read on any thread.</remarks>
    <XmlIgnore>
    Public Overridable ReadOnly Property IsDeviceMissing As Boolean
        Get
            Return False
        End Get
    End Property

#End Region


#Region " Must overrides "

#Disable Warning BC40027 ' Return type of function is not CLS-compliant
    Public MustOverride Function CreatePlayer() As IWavePlayer Implements IAudioOutputInterface.CreatePlayer
#Enable Warning BC40027 ' Return type of function is not CLS-compliant

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether Windows mixes this output with the sound of other programs (shared mode); False for ASIO.
    ''' </summary>
    Public Overridable ReadOnly Property IsShared As Boolean
        Get
            Return True
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' The ID of the Windows audio endpoint this output plays to (<c>MMDevice.ID</c>).
    ''' </summary>
    ''' <returns>Nothing when the output plays past the Windows audio engine (ASIO) or its endpoint is not found</returns>
    ''' <remarks>Asks Windows each time; may throw when the device list cannot be read.</remarks>
    Public Overridable Function FindEndpointId() As String
        Return Nothing
    End Function


    ''' <summary>
    ''' Find the saved device among the present ones.
    ''' </summary>
    ''' <returns>A problem to report in the message list; Nothing when there is none or it was returned already</returns>
    ''' <remarks>Runs on the UI thread.</remarks>
    Public Overridable Function CheckDevice() As String
        Return Nothing
    End Function


    ''' <summary>
    ''' What tells the devices apart: outputs with equal keys play on one device.
    ''' </summary>
    ''' <returns>The output itself for a kind that does not know its device</returns>
    Public Overridable Function GetDeviceKey() As Object
        Return Me
    End Function


#Disable Warning BC40027, BC40028 ' Return and parameter types are not CLS-compliant
    ''' <summary>
    ''' The format a device host opens the device with (<paramref name="player"/>, from <see cref="CreatePlayer"/>):
    ''' IEEE float, the device's rate and all its channels.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the host's thread. A shared output takes the mix format of its Windows endpoint
    ''' (<see cref="FindEndpointId"/>), so Windows converts nothing; 44.1 kHz and <see cref="Channels"/> when the endpoint
    ''' is not known.
    ''' </remarks>
    Public Overridable Function GetHostFormat(player As IWavePlayer) As WaveFormat
        Dim endpointId As String

        Try
            endpointId = FindEndpointId()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            endpointId = Nothing
        End Try

        Dim mix = EndpointLookup.GetMixFormat(endpointId)
        If mix Is Nothing Then Return CreateHostFormat(44100, Math.Max(1, Channels), 0)

        Return CreateHostFormat(mix.SampleRate, mix.Channels, EndpointLookup.GetChannelMask(mix))
    End Function


    ''' <summary>
    ''' The IEEE float format of a device host: plain up to two channels, extensible with the speaker mask above.
    ''' </summary>
    ''' <param name="channelMask">The speakers of the channels; 0: the first <paramref name="channels"/> speakers</param>
    ''' <remarks>Not for ASIO: NAudio converts an extensible format there as integers.</remarks>
    Public Shared Function CreateHostFormat(sampleRate As Integer, channels As Integer, channelMask As Integer) As WaveFormat
        If channels <= 2 Then Return WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, channels)

        Return New WaveFormatExtensible(sampleRate, 32, channels, channelMask)
    End Function


    ''' <summary>
    ''' Open the control panel of the driver that plays the device (<paramref name="player"/>, from
    ''' <see cref="CreatePlayer"/>); nothing for outputs that have none.
    ''' </summary>
    ''' <remarks>Runs on the thread that created the player: a device host's.</remarks>
    Public Overridable Sub ShowControlPanel(player As IWavePlayer)
    End Sub
#Enable Warning BC40027, BC40028 ' Return and parameter types are not CLS-compliant


    ''' <summary>
    ''' The rate the device would be opened at, found without opening a stream: the mix format of the output's Windows
    ''' endpoint.
    ''' </summary>
    ''' <returns>0 when the endpoint is not known (a missing device, test outputs)</returns>
    ''' <remarks>Any thread; asks Windows each time.</remarks>
    Public Overridable Function ReadDeviceSampleRate() As Integer
        Dim endpointId As String

        Try
            endpointId = FindEndpointId()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            Return 0
        End Try

        Return If(EndpointLookup.GetMixFormat(endpointId)?.SampleRate, 0)
    End Function


    ''' <summary>
    ''' Read <see cref="DeviceSampleRate"/> again (<see cref="ReadDeviceSampleRate"/>), unless a device host holds the
    ''' device: then the open stream's rate stands.
    ''' </summary>
    ''' <remarks>Any thread but the audio thread; asks Windows.</remarks>
    Public Sub UpdateDeviceSampleRate()
        If IsDeviceInUse Then Return

        SetDeviceSampleRate(ReadDeviceSampleRate())
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The number of channels Windows mixes the endpoint in.
    ''' </summary>
    ''' <returns><paramref name="fallback"/> when the endpoint is not known or cannot be read</returns>
    ''' <remarks>Any thread; asks Windows.</remarks>
    Protected Shared Function ReadEndpointChannels(endpointId As String, fallback As Integer) As Integer
        Dim mix = EndpointLookup.GetMixFormat(endpointId)

        Return If(mix Is Nothing OrElse mix.Channels < 1, fallback, mix.Channels)
    End Function

#End Region

End Class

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
        OnDeviceInUseChanged()
    End Sub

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


    ''' <summary>
    ''' Whether this output can play through a device host: one stream per device for all sounds
    ''' (<see cref="OutputDeviceHosts.IsHosted"/> decides).
    ''' </summary>
    Public Overridable ReadOnly Property IsHostable As Boolean
        Get
            Return False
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
    ''' <remarks>Runs on the host's thread.</remarks>
    Public Overridable Function GetHostFormat(player As IWavePlayer) As WaveFormat
        Return WaveFormat.CreateIeeeFloatWaveFormat(44100, Math.Max(1, Channels))
    End Function
#Enable Warning BC40027, BC40028 ' Return and parameter types are not CLS-compliant

#End Region


#Region " Utility "

    ''' <summary>
    ''' The device came into use by a device host, or was released (<see cref="IsDeviceInUse"/>).
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Protected Overridable Sub OnDeviceInUseChanged()
    End Sub

#End Region

End Class

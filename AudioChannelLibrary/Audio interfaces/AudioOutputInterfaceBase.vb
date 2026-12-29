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

#End Region

End Class

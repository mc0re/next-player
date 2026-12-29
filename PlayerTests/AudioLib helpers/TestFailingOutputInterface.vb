Imports AudioChannelLibrary
Imports NAudio.Wave


''' <summary>
''' A mono output whose players fail on demand, or which has no device at all.
''' </summary>
<Serializable>
Public Class TestFailingOutputInterface
    Inherits AudioOutputInterfaceBase

#Region " Properties "

    ''' <summary>
    ''' No player can be created, as for a missing device.
    ''' </summary>
    Public Property IsUnavailable As Boolean


    Public Property ThrowOnInit As Boolean


    Public Property ThrowOnPlay As Boolean


    Public Property ThrowOnStop As Boolean


    ''' <summary>
    ''' Like ASIO: Windows does not mix it with other programs.
    ''' </summary>
    Public Property IsExclusive As Boolean


    ''' <summary>
    ''' Plays through a device host, like ASIO.
    ''' </summary>
    Public Property Hosted As Boolean


    ''' <summary>
    ''' Outputs with the same key share a device; Nothing: a device of its own.
    ''' </summary>
    Public Property DeviceKey As String


    Public Property HostSampleRate As Integer = 44100


    ''' <summary>
    ''' The players created so far.
    ''' </summary>
    Friend ReadOnly Property Players As New List(Of TestFailingWavePlayer)()

#End Region


#Region " Init and clean-up "

    Public Sub New()
        Channels = 1
    End Sub

#End Region


#Region " AudioOutputInterfaceBase implementation "

    Public Overrides Function CreatePlayer() As IWavePlayer
        If IsUnavailable Then Return Nothing

        Dim pl As New TestFailingWavePlayer With {.ThrowOnInit = ThrowOnInit, .ThrowOnPlay = ThrowOnPlay, .ThrowOnStop = ThrowOnStop}

        SyncLock Players
            Players.Add(pl)
        End SyncLock

        Return pl
    End Function


    Public Overrides ReadOnly Property IsShared As Boolean
        Get
            Return Not IsExclusive
        End Get
    End Property


    Public Overrides ReadOnly Property IsHostable As Boolean
        Get
            Return Hosted
        End Get
    End Property


    Public Overrides Function GetDeviceKey() As Object
        Return If(DeviceKey, MyBase.GetDeviceKey())
    End Function


    Public Overrides Function GetHostFormat(player As IWavePlayer) As WaveFormat
        Return WaveFormat.CreateIeeeFloatWaveFormat(HostSampleRate, Channels)
    End Function

#End Region

End Class

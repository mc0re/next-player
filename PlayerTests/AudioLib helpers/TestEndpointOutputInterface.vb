Imports AudioChannelLibrary
Imports NAudio.Wave


''' <summary>
''' A stereo output interface whose Windows endpoint is given by the test, or whose lookup fails.
''' </summary>
<Serializable>
Public Class TestEndpointOutputInterface
    Inherits AudioOutputInterfaceBase

    Public Property EndpointId As String


    Public Property IsLookupFailing As Boolean


    Public ReadOnly Property LookupCount As Integer


    Public Sub New()
        Channels = 2
    End Sub


    Public Overrides Function CreatePlayer() As IWavePlayer
        Return New TestWavePlayer(Channels)
    End Function


    Public Overrides Function FindEndpointId() As String
        _LookupCount += 1
        If IsLookupFailing Then Throw New InvalidOperationException("Lookup failed")

        Return EndpointId
    End Function

End Class

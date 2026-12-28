Imports AudioChannelLibrary
Imports Common


''' <summary>
''' The logical channels of a playlist: the one channel 1.
''' </summary>
Friend Class TestAudioChannelStorage
    Implements IAudioChannelStorage

#Region " Fields "

    Private ReadOnly mLogical As New TestChannelCollection(Of AudioLogicalChannel)()

#End Region


#Region " Properties "

    Public ReadOnly Property Logical As IChannelCollection(Of AudioLogicalChannel) Implements IAudioChannelStorage.Logical
        Get
            Return mLogical
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        mLogical.Add(New AudioLogicalChannel() With {.Channel = 1})
    End Sub

#End Region


#Region " IAudioChannelStorage implementation "

    Public Sub StopAllTests() Implements IAudioChannelStorage.StopAllTests
    End Sub

#End Region

End Class

Imports Common


''' <summary>
''' A line the message list shows: its level and its text without the prefix.
''' </summary>
Public Class MessageShownEventArgs
    Inherits EventArgs

#Region " Properties "

    Public ReadOnly Property Level As MessageLevels


    Public ReadOnly Property Text As String

#End Region


#Region " Init and clean-up "

    Public Sub New(level As MessageLevels, text As String)
        Me.Level = level
        Me.Text = text
    End Sub

#End Region

End Class

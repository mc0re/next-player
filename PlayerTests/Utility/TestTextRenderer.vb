Imports TextChannelLibrary


''' <summary>
''' A text window without a window: records what it was told to show.
''' </summary>
Public Class TestTextRenderer
    Implements ITextRenderer

    Public Property ScrollPosition As Double Implements ITextRenderer.ScrollPosition


    ''' <summary>
    ''' The text shown now; Nothing when hidden.
    ''' </summary>
    Public Property ShownText As String


    Public Property ShowCount As Integer


    Public Sub Show(text As String) Implements ITextRenderer.Show
        ShownText = text
        ShowCount += 1
    End Sub


    Public Sub Hide() Implements ITextRenderer.Hide
        ShownText = Nothing
    End Sub

End Class

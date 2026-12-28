Imports TextChannelLibrary


''' <summary>
''' Creates <see cref="TestTextRenderer"/>s and keeps the last one of each text output, by its channel number.
''' </summary>
Public Class TestTextRendererFactory
    Implements ITextRendererFactory

    Public ReadOnly Property Renderers As New Dictionary(Of Integer, TestTextRenderer)()


    ''' <summary>
    ''' The text the output shows now; Nothing when it shows none or never showed any.
    ''' </summary>
    Public Function ShownText(channelNr As Integer) As String
        Dim renderer As TestTextRenderer = Nothing
        If Not Renderers.TryGetValue(channelNr, renderer) Then Return Nothing

        Return renderer.ShownText
    End Function


    Public Function Create(config As RenderTextInterface, channel As TextPhysicalChannel) As ITextRenderer Implements ITextRendererFactory.Create
        Dim renderer As New TestTextRenderer()
        Renderers(channel.Channel) = renderer

        Return renderer
    End Function

End Class

''' <summary>
''' The least width each part of a channel table needs: the columns always shown, the link cells, the device columns.
''' </summary>
Public Class ChannelTableWidths

#Region " Properties "

    ''' <summary>
    ''' The columns without a tag, always shown.
    ''' </summary>
    Public Property Common As Double


    ''' <summary>
    ''' The columns tagged <see cref="ChannelViewRules.LinksTag"/>.
    ''' </summary>
    Public Property Links As Double


    ''' <summary>
    ''' The columns tagged <see cref="ChannelViewRules.DevicesTag"/>.
    ''' </summary>
    Public Property Devices As Double

#End Region


#Region " API "

    ''' <summary>
    ''' The least width of the table with the given parts shown.
    ''' </summary>
    Public Function GetRequiredWidth(showLinks As Boolean, showDevices As Boolean) As Double
        Return Common + If(showLinks, Links, 0) + If(showDevices, Devices, 0)
    End Function


    ''' <summary>
    ''' Add up the columns of a table by their tags.
    ''' </summary>
    ''' <param name="columns">
    ''' Per column: its tag, whether it is a star column, its minimum width and the widest content of its cells (cells
    ''' of hidden columns included: they are measured all the same)
    ''' </param>
    ''' <remarks>A star column needs its minimum, any other column its widest content.</remarks>
    Public Shared Function FromColumns(
            columns As IEnumerable(Of (Tag As String, IsStar As Boolean, MinWidth As Double, ContentWidth As Double))) As ChannelTableWidths
        Dim widths As New ChannelTableWidths()

        For Each col In columns
            Dim width = If(col.IsStar, col.MinWidth, Math.Max(col.MinWidth, col.ContentWidth))

            Select Case col.Tag
                Case ChannelViewRules.LinksTag
                    widths.Links += width
                Case ChannelViewRules.DevicesTag
                    widths.Devices += width
                Case Else
                    widths.Common += width
            End Select
        Next

        Return widths
    End Function

#End Region

End Class

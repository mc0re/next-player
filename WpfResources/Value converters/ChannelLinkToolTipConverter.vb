Imports System.Globalization
Imports AudioChannelLibrary
Imports Common


''' <summary>
''' The tool tip of a cell of the link matrix: what a click does, the two channels and the link's state.
''' </summary>
''' <remarks>
''' Values: the logical channel (<see cref="IChannel"/>), the physical channel, the link or Nothing; further values only
''' make the binding read again (the cell's IsMouseOver).
''' </remarks>
Public Class ChannelLinkToolTipConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 3 Then Return Nothing

        Dim logical = TryCast(values(0), IChannel)
        Dim physical = TryCast(values(1), IChannel)
        If logical Is Nothing OrElse physical Is Nothing Then Return Nothing

        Return GetToolTip(logical, physical, TryCast(values(2), IChannelLink))
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' "Add link: 3 Test to 4 Audio device" without a link; "Edit link: ..." with the volume or "disabled" with one.
    ''' </summary>
    Public Shared Function GetToolTip(logical As IChannel, physical As IChannel, link As IChannelLink) As String
        Dim channels = $"{ChannelTextConverter.Format(logical.Channel, logical.Description)} to {ChannelTextConverter.Format(physical.Channel, physical.Description)}"
        If link Is Nothing Then Return "Add link: " & channels
        If Not link.IsEnabled Then Return $"Edit link: {channels}, disabled"

        Dim volume = TryCast(link, IVolumeController)
        If volume Is Nothing Then Return "Edit link: " & channels

        Return $"Edit link: {channels}, {volume.Volume.ToString("p0", CultureInfo.InvariantCulture)}"
    End Function

#End Region

End Class

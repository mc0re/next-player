Imports System.Globalization
Imports AudioChannelLibrary


''' <summary>
''' The balance values of the ticked channels of a link's mapping, for the dots of the balance control.
''' </summary>
''' <remarks>
''' Values: the <see cref="AudioChannelLinkMapping"/> and its <see cref="AudioChannelLinkMapping.MappingList"/> (bound
''' only to convert again when a tick changes). Nothing (no dots) when fewer than two channels are ticked: the balance
''' is not used then.
''' </remarks>
Public Class MappingChannelPositionsConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 1 Then Return Nothing

        Dim mapping = TryCast(values(0), AudioChannelLinkMapping)
        If mapping Is Nothing Then Return Nothing

        Dim pannings = GetTickedChannelPannings(mapping)
        If pannings.Length < 2 Then Return Nothing

        Return pannings.Select(Function(p) CDbl(p)).ToArray()
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region

End Class

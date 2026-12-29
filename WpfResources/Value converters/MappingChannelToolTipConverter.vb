Imports System.Globalization
Imports AudioChannelLibrary


''' <summary>
''' The tool tip of a check box of a link's mapping: which channel of which files it sends to the output.
''' </summary>
''' <remarks>
''' Values: the <see cref="AudioChannelMappingItem"/> and its <see cref="AudioChannelLinkMapping"/>. Nothing (no tool
''' tip) when one is missing.
''' </remarks>
Public Class MappingChannelToolTipConverter
    Implements IMultiValueConverter

#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 2 Then Return Nothing

        Dim item = TryCast(values(0), AudioChannelMappingItem)
        Dim mapping = TryCast(values(1), AudioChannelLinkMapping)
        If item Is Nothing OrElse mapping Is Nothing Then Return Nothing

        Dim idx = mapping.MappingList.IndexOf(item)
        If idx < 0 Then Return Nothing

        Return GetToolTip(idx, mapping.MappingList.Count)
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The tool tip of the check box of the given source channel (0..) for files of the given number of channels.
    ''' </summary>
    Public Shared Function GetToolTip(channelIdx As Integer, channelCount As Integer) As String
        Select Case channelCount
            Case 1
                Return "Play mono files on this output"
            Case 2
                Return $"Send the {If(channelIdx = 0, "left", "right")} channel of stereo files to this output"
            Case Else
                Return $"Send channel {channelIdx + 1} of {channelCount}-channel files to this output"
        End Select
    End Function

#End Region

End Class

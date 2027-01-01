Imports System.Globalization
Imports System.Text
Imports AudioChannelLibrary


''' <summary>
''' The outputs that clipped in this show (a list of <see cref="ClippedOutput"/>): a short line for the main window, or
''' with the parameter "ToolTip" one line per output with what played on it.
''' </summary>
Public Class ClippedOutputsTextConverter
    Implements IValueConverter

#Region " Constants "

    ''' <summary>
    ''' The most outputs the short text names before "...".
    ''' </summary>
    Public Const MaxOutputsShown As Integer = 3


    ''' <summary>
    ''' The longest description the short text shows whole; longer ones are cut and end in "...".
    ''' </summary>
    Public Const MaxDescriptionLength As Integer = 12


    ''' <summary>
    ''' Joins an output's number and description in the short text, so that a wrapped line keeps them together.
    ''' </summary>
    Public Const NoBreakSpace As Char = ChrW(&HA0)

#End Region


#Region " IValueConverter implementation "

    Public Function Convert(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IValueConverter.Convert
        Dim outputs = TryCast(value, IReadOnlyList(Of ClippedOutput))
        If String.Equals(TryCast(parameter, String), "ToolTip", StringComparison.Ordinal) Then Return GetToolTip(outputs)

        Return GetShortText(outputs)
    End Function


    Public Function ConvertBack(value As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' "Clipped: 2 Left, 4 Sub": number and shortened description of the first outputs, each joined by
    ''' <see cref="NoBreakSpace"/>; empty for none.
    ''' </summary>
    Public Shared Function GetShortText(outputs As IReadOnlyList(Of ClippedOutput)) As String
        If outputs Is Nothing OrElse outputs.Count = 0 Then Return String.Empty

        Dim shown = outputs.Take(MaxOutputsShown).Select(
            Function(o) ChannelTextConverter.Format(o.Output.Channel, Shorten(o.Output.Description)).Replace(" "c, NoBreakSpace))
        Dim text = "Clipped: " & String.Join(", ", shown)

        Return If(outputs.Count > MaxOutputsShown, text & ", ...", text)
    End Function


    ''' <summary>
    ''' The description cut to <see cref="MaxDescriptionLength"/> characters, ending in "...", when it is longer.
    ''' </summary>
    Public Shared Function Shorten(description As String) As String
        If description Is Nothing OrElse description.Length <= MaxDescriptionLength Then Return description

        Return description.Substring(0, MaxDescriptionLength - 3).TrimEnd() & "..."
    End Function


    ''' <summary>
    ''' One line per output with what played on it, under a heading and above the remedy; Nothing for none.
    ''' </summary>
    Public Shared Function GetToolTip(outputs As IReadOnlyList(Of ClippedOutput)) As String
        If outputs Is Nothing OrElse outputs.Count = 0 Then Return Nothing

        Dim builder As New StringBuilder()
        builder.AppendLine("Clipped physical channels in this show:")

        For Each o In outputs
            Dim channel = ChannelTextConverter.Format(o.Output.Channel, o.Output.Description)
            builder.AppendLine("  " & If(String.IsNullOrEmpty(o.ItemText), channel, $"{channel}: {o.ItemText}"))
        Next

        builder.Append("Lower the volume of what plays on them")

        Return builder.ToString()
    End Function

#End Region

End Class

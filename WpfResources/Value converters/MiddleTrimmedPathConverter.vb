Imports System.Globalization
Imports System.Windows.Controls
Imports System.Windows.Media


''' <summary>
''' A path that fits the width of its text block: folders are left out from the middle (<c>C:\...\Theatre\2025</c>), so
''' the drive and the last folders stay.
''' </summary>
''' <remarks>
''' Values: the path, the width available, the TextBlock that shows it (its font measures the text) and optionally a
''' text put before the path (e.g. "Not found: "); further values only make the binding convert again (font size).
''' A path that does not fit even with only its last folder is returned with that folder; the text block's own
''' trimming cuts it.
''' </remarks>
Public Class MiddleTrimmedPathConverter
    Implements IMultiValueConverter

#Region " Constants "

    Private Const Ellipsis = "..."

#End Region


#Region " IMultiValueConverter implementation "

    Public Function Convert(values As Object(), targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length = 0 Then Return String.Empty

        Dim path = If(TryCast(values(0), String), String.Empty)
        Dim width = If(values.Length > 1 AndAlso TypeOf values(1) Is Double, CDbl(values(1)), Double.PositiveInfinity)
        Dim textBlock = If(values.Length > 2, TryCast(values(2), TextBlock), Nothing)
        Dim prefix = If(If(values.Length > 3, TryCast(values(3), String), Nothing), String.Empty)

        If textBlock Is Nothing OrElse Double.IsNaN(width) OrElse width <= 0 Then Return prefix & path

        Return prefix & TrimMiddle(path, Function(candidate) MeasureWidth(textBlock, prefix & candidate) <= width)
    End Function


    Public Function ConvertBack(value As Object, targetTypes As Type(), parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The path itself when it fits, else its root, "..." and as many of its last parts as fit; at least the last part.
    ''' </summary>
    Public Shared Function TrimMiddle(path As String, fits As Func(Of String, Boolean)) As String
        If String.IsNullOrEmpty(path) OrElse fits(path) Then Return path

        Dim root = GetRoot(path)
        Dim parts = path.Substring(Math.Min(root.Length, path.Length)).Split({"\"c, "/"c}, StringSplitOptions.RemoveEmptyEntries)

        If parts.Length < 2 Then Return path

        For keep = parts.Length - 1 To 1 Step -1
            Dim candidate = root & Ellipsis & "\" & String.Join("\", parts.Skip(parts.Length - keep))

            If keep = 1 OrElse fits(candidate) Then Return candidate
        Next

        Return path
    End Function

#End Region


#Region " Utility "

    Private Shared Function GetRoot(path As String) As String
        Dim root As String

        Try
            root = IO.Path.GetPathRoot(path)
        Catch ex As ArgumentException
            Return String.Empty
        End Try

        If String.IsNullOrEmpty(root) Then Return String.Empty

        If Not (root.EndsWith("\") OrElse root.EndsWith("/")) Then root &= "\"

        Return root
    End Function


    Private Shared Function MeasureWidth(textBlock As TextBlock, text As String) As Double
        Dim typeface As New Typeface(textBlock.FontFamily, textBlock.FontStyle, textBlock.FontWeight, textBlock.FontStretch)
        Dim formatted As New FormattedText(text, CultureInfo.CurrentUICulture, textBlock.FlowDirection, typeface,
                                           textBlock.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(textBlock).PixelsPerDip)

        Return formatted.WidthIncludingTrailingWhitespace
    End Function

#End Region

End Class

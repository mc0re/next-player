Imports System.Globalization
Imports System.Windows.Media


''' <summary>
''' True when a colour of the second value can hardly be told from a colour of the first one.
''' </summary>
''' <remarks>
''' A value is a colour, a brush (a gradient counts as its mean colour along its axis) or a drawing image (the brushes
''' and pens of its drawings). A missing, unknown or transparent value gives False. Further values are ignored: they
''' may be bound only to evaluate the binding again.
''' </remarks>
Public Class ColorsAlikeConverter
    Implements IMultiValueConverter

#Region " Properties "

    ''' <summary>
    ''' The largest distance of two colours (RGB, 0 to 441) taken as alike.
    ''' </summary>
    Public Property Tolerance As Double = 48

#End Region


#Region " IMultiValueConverter implementation "

    Public Function Convert(values() As Object, targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
        If values Is Nothing OrElse values.Length < 2 Then Return False

        Dim first = GetColors(values(0))
        Dim second = GetColors(values(1))

        Return first.Any(Function(a) second.Any(Function(b) Distance(a, b) <= Tolerance))
    End Function


    Public Function ConvertBack(value As Object, targetTypes() As Type, parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
        Throw New NotSupportedException()
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The colours a value shows, without the transparent ones (alpha below 128).
    ''' </summary>
    Private Shared Function GetColors(value As Object) As List(Of Color)
        Dim result As New List(Of Color)()
        AddColors(value, result)

        Return result.Where(Function(c) c.A >= 128).ToList()
    End Function


    Private Shared Sub AddColors(value As Object, result As List(Of Color))
        If TypeOf value Is Color Then
            result.Add(CType(value, Color))
        ElseIf TypeOf value Is SolidColorBrush Then
            Dim solid = CType(value, SolidColorBrush)
            result.Add(WithOpacity(solid.Color, solid.Opacity))
        ElseIf TypeOf value Is GradientBrush Then
            Dim gradient = CType(value, GradientBrush)

            If gradient.GradientStops.Count > 0 Then
                result.Add(WithOpacity(MeanColor(gradient.GradientStops), gradient.Opacity))
            End If
        ElseIf TypeOf value Is DrawingImage Then
            AddColors(CType(value, DrawingImage).Drawing, result)
        ElseIf TypeOf value Is DrawingGroup Then
            For Each child In CType(value, DrawingGroup).Children
                AddColors(child, result)
            Next
        ElseIf TypeOf value Is GeometryDrawing Then
            Dim geometry = CType(value, GeometryDrawing)
            AddColors(geometry.Brush, result)
            AddColors(geometry.Pen?.Brush, result)
        ElseIf TypeOf value Is GlyphRunDrawing Then
            AddColors(CType(value, GlyphRunDrawing).ForegroundBrush, result)
        End If
    End Sub


    ''' <summary>
    ''' The mean colour of a gradient along its axis from offset 0 to 1; before the first and after the last stop the
    ''' end colours continue.
    ''' </summary>
    Private Shared Function MeanColor(stops As GradientStopCollection) As Color
        Dim sorted = stops.OrderBy(Function(s) s.Offset).ToList()
        Dim offsets As New List(Of Double) From {0.0}
        Dim colors As New List(Of Color) From {sorted.First().Color}

        For Each stp In sorted
            offsets.Add(Math.Min(Math.Max(stp.Offset, 0.0), 1.0))
            colors.Add(stp.Color)
        Next

        offsets.Add(1.0)
        colors.Add(sorted.Last().Color)

        Dim a = 0.0, r = 0.0, g = 0.0, b = 0.0

        For i = 1 To offsets.Count - 1
            Dim weight = (offsets(i) - offsets(i - 1)) / 2
            a += weight * (CDbl(colors(i - 1).A) + colors(i).A)
            r += weight * (CDbl(colors(i - 1).R) + colors(i).R)
            g += weight * (CDbl(colors(i - 1).G) + colors(i).G)
            b += weight * (CDbl(colors(i - 1).B) + colors(i).B)
        Next

        Return Color.FromArgb(CByte(a), CByte(r), CByte(g), CByte(b))
    End Function


    Private Shared Function WithOpacity(clr As Color, opacity As Double) As Color
        Return Color.FromArgb(CByte(clr.A * opacity), clr.R, clr.G, clr.B)
    End Function


    Private Shared Function Distance(a As Color, b As Color) As Double
        Dim dr = CDbl(a.R) - b.R
        Dim dg = CDbl(a.G) - b.G
        Dim db = CDbl(a.B) - b.B

        Return Math.Sqrt(dr * dr + dg * dg + db * db)
    End Function

#End Region

End Class

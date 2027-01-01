Imports AudioChannelLibrary
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Data
Imports System.Windows.Media
Imports PlayerActions
Imports WpfResources


'''<summary>
''' Class containing test cases for all converters.
'''</summary>
<TestClass>
Public Class ConverterTest

    '''<summary>
    '''A test for BooleanNotConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub BooleanNotConverterTest()
        Dim target As IValueConverter = New BooleanNotConverter()
        Dim actual As Object

        actual = target.Convert(False, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(True, actual)

        actual = target.Convert(True, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)
    End Sub


    '''<summary>
    '''A test for BooleanToVisibilityConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub BooleanToVisibilityConverterTest()
        Dim target As IValueConverter = New BooleanToVisibilityConverter()
        Dim actual As Object

        actual = target.Convert(False, GetType(Visibility), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Collapsed, actual)

        actual = target.Convert(True, GetType(Visibility), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Visible, actual)
    End Sub


    '''<summary>
    '''A test for BooleanToWrapConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub BooleanToWrapConverterTest()
        Dim target As IValueConverter = New BooleanToWrapConverter()
        Dim actual As Object

        actual = target.Convert(False, GetType(TextWrapping), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(TextWrapping.NoWrap, actual)

        actual = target.Convert(True, GetType(TextWrapping), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(TextWrapping.Wrap, actual)
    End Sub


    '''<summary>
    '''A test for BrushToStringConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub BrushToStringConverterTest()
        Dim target As IValueConverter = New BrushToStringConverter()
        Dim actual As Object

        ' Forward conversion
        actual = target.Convert(New SolidColorBrush(Colors.Red), GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("#FFFF0000", actual)

        Dim lbr As New LinearGradientBrush()
        lbr.GradientStops.Add(New GradientStop(Colors.Red, 0))
        lbr.GradientStops.Add(New GradientStop(Colors.Blue, 1))
        actual = target.Convert(lbr, GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("#FFFF0000 #FF0000FF", actual)

        ' Back conversion
        actual = target.ConvertBack("#FFFF0000", GetType(Brush), Nothing, CultureInfo.InvariantCulture)
        Dim actualSbr = TryCast(actual, SolidColorBrush)
        Assert.IsNotNull(actualSbr)
        Assert.AreEqual(Colors.Red, actualSbr.Color)

        actual = target.ConvertBack("-#FFFF0000 #FF0000FF", GetType(Brush), Nothing, CultureInfo.InvariantCulture)
        Dim actualLbr = TryCast(actual, LinearGradientBrush)
        Assert.IsNotNull(actualLbr)
        Assert.AreEqual(2, actualLbr.GradientStops.Count)
        Assert.AreEqual(Colors.Red, actualLbr.GradientStops(0).Color)
        Assert.AreEqual(Colors.Blue, actualLbr.GradientStops(1).Color)
    End Sub


    '''<summary>
    '''A test for EnumToVisibilityConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub EnumToVisibilityConverterTest()
        Dim target As IValueConverter = New EnumToVisibilityConverter()
        Dim actual As Object

        actual = target.Convert(HorizontalAlignment.Center, GetType(Visibility), "Center", CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Visible, actual)

        actual = target.Convert(HorizontalAlignment.Center, GetType(Visibility), "Left", CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Collapsed, actual)

        Try
            actual = Nothing
            actual = target.Convert(HorizontalAlignment.Center, GetType(Visibility), "NoSuchValue", CultureInfo.InvariantCulture)
            Assert.Fail("Should throw exception")
        Catch ex As ArgumentException
            Assert.IsNull(actual)
        Catch ex As Exception
            Assert.Fail("Incorrect exception thrown: " & ex.Message)
        End Try

        actual = target.Convert(HorizontalAlignment.Center, GetType(Visibility), HorizontalAlignment.Center, CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Visible, actual)
    End Sub


    '''<summary>
    '''A test for PlayerActionPlaceholderConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub PlayerActionPlaceholderConverterTest()
        Dim target As IValueConverter = New PlayerActionPlaceholderConverter()
        Dim actual As Object

        actual = target.Convert(Nothing, GetType(PlayerAction), Nothing, CultureInfo.InvariantCulture)
        Assert.AreSame(PlayerAction.PlaceHolder, actual)

        actual = target.Convert(New PlayerActionFile(), GetType(PlayerAction), Nothing, CultureInfo.InvariantCulture)
        Assert.AreNotSame(PlayerAction.PlaceHolder, actual)
    End Sub


    '''<summary>
    '''A test for RadioButtonCheckedConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub RadioButtonCheckedConverterTest()
        Dim target As IValueConverter = New RadioButtonCheckedConverter()
        Dim actual As Object

        actual = target.Convert(False, GetType(Boolean), False, CultureInfo.InvariantCulture)
        Assert.AreEqual(True, actual)

        actual = target.Convert(HorizontalAlignment.Center, GetType(Boolean), HorizontalAlignment.Center, CultureInfo.InvariantCulture)
        Assert.AreEqual(True, actual)

        actual = target.Convert(HorizontalAlignment.Center, GetType(Boolean), HorizontalAlignment.Left, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)

        actual = target.ConvertBack(True, GetType(Boolean), HorizontalAlignment.Center, CultureInfo.InvariantCulture)
        Assert.AreEqual(HorizontalAlignment.Center, actual)

        actual = target.ConvertBack(False, GetType(Boolean), HorizontalAlignment.Center, CultureInfo.InvariantCulture)
        Assert.AreEqual(Binding.DoNothing, actual)
    End Sub


    '''<summary>
    '''A test for StringToVisibilityConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub StringToVisibilityConverterTest()
        Dim target As IValueConverter = New StringToVisibilityConverter()
        Dim actual As Object

        actual = target.Convert(String.Empty, GetType(Visibility), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Collapsed, actual)

        actual = target.Convert("Text", GetType(Visibility), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(Visibility.Visible, actual)
    End Sub


    '''<summary>
    '''A test for TimeSpanFormatConverter
    '''</summary>
    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverterTest()
        Dim target As IValueConverter = New TimeSpanFormatConverter()
        Dim actual As Object

        actual = target.Convert(TimeSpan.FromSeconds(3), GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("00:03.000", actual)

        actual = target.Convert(TimeSpan.FromMinutes(4), GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("04:00.000", actual)

        actual = target.Convert(New TimeSpan(1, 2, 3), GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("01:02:03.000", actual)

        actual = target.Convert(TimeSpan.FromSeconds(-5), GetType(String), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual("-00:05.000", actual)

        actual = target.Convert(TimeSpan.FromSeconds(-6), GetType(String), "Start {1}{0:mm\:ss} end", CultureInfo.InvariantCulture)
        Assert.AreEqual("Start -00:06 end", actual)

        actual = target.Convert(TimeSpan.FromSeconds(7), GetType(String), "Start {1}{0:mm\:ss} end", CultureInfo.InvariantCulture)
        Assert.AreEqual("Start 00:07 end", actual)

        actual = target.Convert(TimeSpan.FromSeconds(8), GetType(String), "Start {2}{0:mm\:ss} end", CultureInfo.InvariantCulture)
        Assert.AreEqual("Start +00:08 end", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_MinutesFormatWithHours_HoursShown()
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.Convert(New TimeSpan(1, 10, 0), GetType(String), "{0:mm\:ss\.fff}", CultureInfo.InvariantCulture)

        Assert.AreEqual("01:10:00.000", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_MinutesFormatUnderHour_NoHours()
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.Convert(TimeSpan.FromMinutes(10), GetType(String), "{0:mm\:ss\.fff}", CultureInfo.InvariantCulture)

        Assert.AreEqual("10:00.000", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_TextWithMinutesAndHours_HoursShown()
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.Convert(New TimeSpan(2, 3, 4), GetType(String), "Start + {0:mm\:ss}", CultureInfo.InvariantCulture)

        Assert.AreEqual("Start + 02:03:04", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_NegativeWithHours_HoursShown()
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.Convert(New TimeSpan(-1, -2, -3), GetType(String), "{1}{0:mm\:ss}", CultureInfo.InvariantCulture)

        Assert.AreEqual("-01:02:03", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_FormatWithHours_Unchanged()
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.Convert(New TimeSpan(1, 2, 3), GetType(String), "{0:hh\:mm\:ss}", CultureInfo.InvariantCulture)

        Assert.AreEqual("01:02:03", actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    <DataRow("01:10:00.000", 4200000)>
    <DataRow("10:00.000", 600000)>
    <DataRow("00:03.500", 3500)>
    Public Sub TimeSpanFormatConverter_ConvertBack_Ok(text As String, expectedMs As Integer)
        Dim target As IValueConverter = New TimeSpanFormatConverter()

        Dim actual = target.ConvertBack(text, GetType(TimeSpan), "{0:mm\:ss\.fff}", CultureInfo.InvariantCulture)

        Assert.AreEqual(TimeSpan.FromMilliseconds(expectedMs), actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub TimeSpanFormatConverter_RoundTripWithHours_Ok()
        Dim target As IValueConverter = New TimeSpanFormatConverter()
        Dim original = New TimeSpan(0, 1, 10, 5, 250)

        Dim text = target.Convert(original, GetType(String), "{0:mm\:ss\.fff}", CultureInfo.InvariantCulture)
        Dim actual = target.ConvertBack(text, GetType(TimeSpan), "{0:mm\:ss\.fff}", CultureInfo.InvariantCulture)

        Assert.AreEqual(original, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub RemainingLengthConverter_Subtracts_Ok()
        Dim target As IMultiValueConverter = New RemainingLengthConverter()

        Dim actual = target.Convert({500.0, 5.0, 20.0, 300.0}, GetType(Double), "80", CultureInfo.InvariantCulture)

        Assert.AreEqual(175.0, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub RemainingLengthConverter_BelowMinimum_Minimum()
        Dim target As IMultiValueConverter = New RemainingLengthConverter()

        Dim actual = target.Convert({400.0, 5.0, 20.0, 330.0}, GetType(Double), "80", CultureInfo.InvariantCulture)

        Assert.AreEqual(80.0, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub RemainingLengthConverter_NoParameter_NotNegative()
        Dim target As IMultiValueConverter = New RemainingLengthConverter()

        Dim actual = target.Convert({100.0, 150.0}, GetType(Double), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(0.0, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub RemainingLengthConverter_UnsetValue_Infinity()
        Dim target As IMultiValueConverter = New RemainingLengthConverter()

        Dim actual = target.Convert({500.0, DependencyProperty.UnsetValue}, GetType(Double), "80", CultureInfo.InvariantCulture)

        Assert.AreEqual(Double.PositiveInfinity, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_SameColors_True()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {Colors.White, Colors.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(True, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_BlackAndWhite_False()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {Colors.Black, Colors.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_WithinTolerance_True()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {Color.FromRgb(100, 100, 100), Color.FromRgb(120, 120, 120)}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(True, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_BeyondTolerance_False()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {Color.FromRgb(100, 100, 100), Color.FromRgb(140, 140, 140)}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_TransparentBrush_False()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {Brushes.Transparent, Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)

        actual = target.Convert(New Object() {New SolidColorBrush(Colors.White) With {.Opacity = 0.2}, Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_MissingValue_False()
        Dim target As New ColorsAlikeConverter()

        Dim actual = target.Convert(New Object() {DependencyProperty.UnsetValue, Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)

        actual = target.Convert(New Object() {Nothing, Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)

        actual = target.Convert(New Object() {Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_DrawingImageInFillColor_True()
        Dim target As New ColorsAlikeConverter()
        Dim group As New DrawingGroup()
        group.Children.Add(New GeometryDrawing() With {.Geometry = Geometry.Parse("M 0,0 L 10,10"), .Pen = New Pen(Brushes.White, 2)})
        Dim image As New DrawingImage(group)

        Dim actual = target.Convert(New Object() {image, Brushes.White}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(True, actual)

        actual = target.Convert(New Object() {image, New SolidColorBrush(Color.FromRgb(&H8B, &H86, &H81))}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_DrawingImageAnyColor_True()
        Dim target As New ColorsAlikeConverter()
        Dim group As New DrawingGroup()
        group.Children.Add(New GeometryDrawing() With {.Geometry = Geometry.Parse("M 0,0 L 10,10"), .Brush = Brushes.Orange})
        group.Children.Add(New GeometryDrawing() With {.Geometry = Geometry.Parse("M 0,0 L 10,10"), .Pen = New Pen(Brushes.White, 2)})
        Dim image As New DrawingImage(group)

        Dim actual = target.Convert(New Object() {Brushes.White, image}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(True, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ColorsAlikeConverter_GradientMean_Ok()
        Dim target As New ColorsAlikeConverter()
        Dim gradient As New LinearGradientBrush(Colors.Black, Colors.White, 90.0)

        Dim actual = target.Convert(New Object() {gradient, Color.FromRgb(128, 128, 128)}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(True, actual)

        actual = target.Convert(New Object() {gradient, Colors.Black}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)
        Assert.AreEqual(False, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    <DataRow("#FF000000", True)>
    <DataRow("#FF8B8681", False)>
    <DataRow("#FF704378", False)>
    Public Sub ColorsAlikeConverter_RectButtonGradients_Ok(baseColor As String, expected As Boolean)
        Dim target As New ColorsAlikeConverter()
        Dim baseClr = CType(ColorConverter.ConvertFromString(baseColor), Color)
        Dim plain = RectButtonGradient(baseClr, "0", "0.4", "0.1", "-0.2")
        Dim pressed = RectButtonGradient(baseClr, "-0.2", "0.2", "-0.1", "-0.4")

        Dim actual = target.Convert(New Object() {plain, pressed}, GetType(Boolean), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(expected, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_DarkFill_FirstInk()
        Dim target As New ContrastingInkConverter()
        Dim fill = CType(ColorConverter.ConvertFromString("#FF282828"), Color)
        Dim first = CType(ColorConverter.ConvertFromString("#FFD3D3D3"), Color)
        Dim second = CType(ColorConverter.ConvertFromString("#FF000000"), Color)

        Dim actual = target.Convert(New Object() {fill, first, second}, GetType(Color), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(first, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_LightFill_SecondInk()
        Dim target As New ContrastingInkConverter()
        Dim fill = CType(ColorConverter.ConvertFromString("#FFEAFC56"), Color)
        Dim first = CType(ColorConverter.ConvertFromString("#FFD3D3D3"), Color)
        Dim second = CType(ColorConverter.ConvertFromString("#FF282828"), Color)

        Dim actual = target.Convert(New Object() {fill, first, second}, GetType(Color), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(second, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_FlatViolet_FirstInk()
        Dim target As New ContrastingInkConverter()
        Dim fill = CType(ColorConverter.ConvertFromString("#FF7F19FA"), Color)
        Dim first = CType(ColorConverter.ConvertFromString("#FFD3D3D3"), Color)
        Dim second = CType(ColorConverter.ConvertFromString("#FF282828"), Color)

        Dim actual = target.Convert(New Object() {fill, first, second}, GetType(Color), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(first, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_RoundViolet_SecondInk()
        Dim target As New ContrastingInkConverter()
        Dim fill = CType(ColorConverter.ConvertFromString("#FF7F19FA"), Color)
        Dim first = CType(ColorConverter.ConvertFromString("#FFD3D3D3"), Color)
        Dim second = CType(ColorConverter.ConvertFromString("#FF282828"), Color)

        Dim actual = target.Convert(New Object() {fill, first, second}, GetType(Color), "Round", CultureInfo.InvariantCulture)

        Assert.AreEqual(second, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_NotAColour_Unset()
        Dim target As New ContrastingInkConverter()
        Dim fill = CType(ColorConverter.ConvertFromString("#FF282828"), Color)
        Dim second = CType(ColorConverter.ConvertFromString("#FF000000"), Color)

        Dim actual = target.Convert(New Object() {fill, Nothing, second}, GetType(Color), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(DependencyProperty.UnsetValue, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub ContrastingInkConverter_BlackWhite_21()
        Assert.AreEqual(21.0, ContrastingInkConverter.ContrastRatio(Colors.Black, Colors.White), 0.001)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub CapsCentringConverter_SegoeUI_Up()
        Dim target As New CapsCentringConverter()

        Dim actual = CType(target.Convert(New Object() {New FontFamily("Segoe UI"), 100.0}, GetType(Transform), Nothing, CultureInfo.InvariantCulture), TranslateTransform)

        Assert.AreEqual(0.0, actual.X, 0.000001)
        Assert.AreEqual(-6.396484375, actual.Y, 0.000001)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub CapsCentringConverter_HalfSize_HalfShift()
        Dim target As New CapsCentringConverter()
        Dim family As New FontFamily("Segoe UI")

        Dim full = CType(target.Convert(New Object() {family, 100.0}, GetType(Transform), Nothing, CultureInfo.InvariantCulture), TranslateTransform)
        Dim half = CType(target.Convert(New Object() {family, 50.0}, GetType(Transform), Nothing, CultureInfo.InvariantCulture), TranslateTransform)

        Assert.AreEqual(full.Y / 2, half.Y, 0.000001)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub CapsCentringConverter_MissingValue_Identity()
        Dim target As New CapsCentringConverter()

        Dim noFamily = target.Convert(New Object() {DependencyProperty.UnsetValue, 12.0}, GetType(Transform), Nothing, CultureInfo.InvariantCulture)
        Dim noSize = target.Convert(New Object() {New FontFamily("Segoe UI"), DependencyProperty.UnsetValue}, GetType(Transform), Nothing, CultureInfo.InvariantCulture)

        Assert.AreSame(Transform.Identity, noFamily)
        Assert.AreSame(Transform.Identity, noSize)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    <DataRow(0, 1, "Play mono files on this output")>
    <DataRow(0, 2, "Send the left channel of stereo files to this output")>
    <DataRow(1, 2, "Send the right channel of stereo files to this output")>
    <DataRow(2, 6, "Send channel 3 of 6-channel files to this output")>
    Public Sub MappingChannelToolTipConverter_Channel_Ok(channelIdx As Integer, channelCount As Integer, expected As String)
        Dim mapping As New AudioChannelLinkMapping(channelCount, 0)
        Dim target As New MappingChannelToolTipConverter()

        Dim actual = target.Convert(New Object() {mapping.MappingList(channelIdx), mapping}, GetType(Object), Nothing, CultureInfo.InvariantCulture)

        Assert.AreEqual(expected, actual)
    End Sub


    <TestMethod(), TestCategory("Converters")>
    Public Sub MappingChannelToolTipConverter_MissingValue_NoToolTip()
        Dim mapping As New AudioChannelLinkMapping(2, 0)
        Dim target As New MappingChannelToolTipConverter()

        Assert.IsNull(target.Convert(New Object() {DependencyProperty.UnsetValue, mapping}, GetType(Object), Nothing, CultureInfo.InvariantCulture))
        Assert.IsNull(target.Convert(New Object() {New AudioChannelMappingItem(), mapping}, GetType(Object), Nothing, CultureInfo.InvariantCulture))
    End Sub


    ' Builds a button gradient like RectButtonBackgroundBrush in WpfTemplates\Skins\Colors.xaml.
    Private Shared Function RectButtonGradient(baseColor As Color, ParamArray changes() As String) As LinearGradientBrush
        Dim offsets = {0.0, 0.1, 0.22, 1.0}
        Dim converter As New ColorChangerConverter()
        Dim result As New LinearGradientBrush() With {.StartPoint = New Point(0.5, 0), .EndPoint = New Point(0.5, 1)}

        For i = 0 To changes.Length - 1
            Dim stopColor = CType(converter.Convert(baseColor, GetType(Color), changes(i), CultureInfo.InvariantCulture), Color)
            result.GradientStops.Add(New GradientStop(stopColor, offsets(i)))
        Next

        Return result
    End Function

End Class

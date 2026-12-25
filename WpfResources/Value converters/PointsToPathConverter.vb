Imports System.Globalization
Imports System.Windows.Media
Imports PlayerActions


''' <summary>
''' Parameters:
''' - Points (collection of AutomationPoint)
''' - HasDuration flag
''' - Duration
''' - NoDurationFactor
''' </summary>
''' <remarks>
''' The area lies between the value 0 and the curve. Values from <see cref="MinimumY"/> to 1 are drawn as 0 to 1, so
''' that the templates can fix the drawing's height to 1. As Y=0 is top and Y=1 bottom, they need to be reversed in
''' UI. This is done by ScaleTransform(ScaleY = -1).
''' </remarks>
<ValueConversion(GetType(IEnumerable(Of AutomationPoint)), GetType(Geometry))>
Public Class PointsToPathConverter
	Implements IMultiValueConverter

#Region " DefaultDuration property "

	''' <summary>
	''' Used when there is no duration and no points or just one point.
	''' </summary>
	Public Property DefaultDuration As TimeSpan = TimeSpan.FromSeconds(1)

#End Region


#Region " Properties "

	''' <summary>
	''' The lowest value of a point (0 for a volume, -1 for a position); the highest is 1.
	''' </summary>
	Public Property MinimumY As Double = 0


	''' <summary>
	''' Whether the curve is flat at the first point's value before the first point; else it rises from 0.
	''' </summary>
	Public Property HoldsFirstValue As Boolean


	''' <summary>
	''' The value drawn for a list without points.
	''' </summary>
	Public Property EmptyValue As Double = 1

#End Region


#Region " Duration calculator "

	Private Shared ReadOnly MaxPosConv As New MaxPositionConverter()

#End Region


#Region " IMultiValueConverter implementation "

	Public Function Convert(values As Object(), targetType As Type, parameter As Object, culture As CultureInfo) As Object Implements IMultiValueConverter.Convert
		' Get arguments
		If values.Count < 4 Then Throw New ArgumentException("PointsToPathConverter must have 3 arguments")

		MaxPosConv.DefaultMaximum = DefaultDuration.TotalMilliseconds

		Dim lastXobj = MaxPosConv.Convert(values, targetType, parameter, culture)
		If lastXobj Is Binding.DoNothing Then
			' This covers all 
			Return Binding.DoNothing
		End If

		Dim pointList = TryCast(values(0), IEnumerable(Of AutomationPoint)).ToList()

		' Start with the first point.
		' If no points, (0, EmptyValue) is the default.
		Dim firstPoint = If(pointList.Any(),
			New Point(pointList.First().X, ScaleValue(pointList.First().Y)),
			New Point(0, ScaleValue(EmptyValue)))
		Dim lastPt = firstPoint
		Dim lastX = CDbl(lastXobj)
		Dim baseline = ScaleValue(0)

		Dim lines As New List(Of LineSegment)()

		If HoldsFirstValue Then
			lines.Add(New LineSegment(New Point(0, firstPoint.Y), False))
		End If

		lines.Add(New LineSegment(firstPoint, False))

		For Each nextPt In pointList.Skip(1).Select(Function(ap) New Point(ap.X, ScaleValue(ap.Y)))
			Dim revPt = nextPt
			If revPt.X > lastX Then Exit For

			lines.Add(New LineSegment(revPt, True))
			lastPt = revPt
		Next

		' Continue the line until the end of canvas.
		lines.Add(New LineSegment(New Point(lastX, lastPt.Y), True))

		' Make sure the line meets the baseline.
		If lastPt.Y <> baseline Then
			lines.Add(New LineSegment(New Point(lastX, baseline), False))
		End If

		Dim geom As New PathGeometry()
		geom.Figures.Add(New PathFigure(New Point(0, baseline), lines, True))

		Return geom
	End Function


	Public Function ConvertBack(value As Object, targetTypes As Type(), parameter As Object, culture As CultureInfo) As Object() Implements IMultiValueConverter.ConvertBack
		Throw New NotImplementedException()
	End Function

#End Region


#Region " Utility "

	''' <summary>
	''' The value's place between <see cref="MinimumY"/> (0) and 1 (1).
	''' </summary>
	Private Function ScaleValue(value As Double) As Double
		Return (value - MinimumY) / (1 - MinimumY)
	End Function

#End Region

End Class

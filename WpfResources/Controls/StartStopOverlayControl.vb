Public Class StartStopOverlayControl
	Inherits Control

#Region " Constants "

	''' <summary>
	''' Room the pennant needs right of the mark, in pixels; nearer to the right end it points left.
	''' </summary>
	Private Const PennantRoom As Double = 14


	''' <summary>
	''' Room on each side of the start and stop lines where they can be grabbed, in pixels.
	''' </summary>
	Private Const LineGrabReach As Double = 3

#End Region


#Region " StartPosition dependency property "

	Public Shared ReadOnly StartPositionProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(StartPosition), GetType(TimeSpan), GetType(StartStopOverlayControl),
		New FrameworkPropertyMetadata(TimeSpan.Zero, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
									  New PropertyChangedCallback(AddressOf StartPositionChanged)))


	Public Property StartPosition As TimeSpan
		Get
			Return CType(GetValue(StartPositionProperty), TimeSpan)
		End Get
		Set(value As TimeSpan)
			SetValue(StartPositionProperty, value)
		End Set
	End Property


	Private Shared Sub StartPositionChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = CType(obj, StartStopOverlayControl)
		this.StartGridLength = ConvertPositionToLength(this.StartPosition, this.Duration, this.ActualWidth)
	End Sub

#End Region


#Region " StopPosition dependency property "

	Public Shared ReadOnly StopPositionProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(StopPosition), GetType(TimeSpan), GetType(StartStopOverlayControl),
		New FrameworkPropertyMetadata(TimeSpan.Zero, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
									  New PropertyChangedCallback(AddressOf StopPositionChanged)))


	Public Property StopPosition As TimeSpan
		Get
			Return CType(GetValue(StopPositionProperty), TimeSpan)
		End Get
		Set(value As TimeSpan)
			SetValue(StopPositionProperty, value)
		End Set
	End Property


	Private Shared Sub StopPositionChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = CType(obj, StartStopOverlayControl)
		this.StopGridLength = ConvertPositionToLength(this.StopPosition, this.Duration, this.ActualWidth)
	End Sub

#End Region


#Region " Duration dependency property "

	Public Shared ReadOnly DurationProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Duration), GetType(TimeSpan), GetType(StartStopOverlayControl),
		New PropertyMetadata(New PropertyChangedCallback(AddressOf DurationChanged)))


	Public Property Duration As TimeSpan
		Get
			Return CType(GetValue(DurationProperty), TimeSpan)
		End Get
		Set(value As TimeSpan)
			SetValue(DurationProperty, value)
		End Set
	End Property


	Private Shared Sub DurationChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		StartPositionChanged(obj, args)
		StopPositionChanged(obj, args)
		CType(obj, StartStopOverlayControl).UpdatePlayFromMark()
	End Sub

#End Region


#Region " PlayFromPosition dependency property "

	Public Shared ReadOnly PlayFromPositionProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(PlayFromPosition), GetType(TimeSpan?), GetType(StartStopOverlayControl),
		New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf PlayFromPositionChanged)))


	''' <summary>
	''' Where a manual start begins (the "play from here" mark); Nothing when there is no mark.
	''' </summary>
	Public Property PlayFromPosition As TimeSpan?
		Get
			Return CType(GetValue(PlayFromPositionProperty), TimeSpan?)
		End Get
		Set(value As TimeSpan?)
			SetValue(PlayFromPositionProperty, value)
		End Set
	End Property


	Private Shared Sub PlayFromPositionChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		CType(obj, StartStopOverlayControl).UpdatePlayFromMark()
	End Sub

#End Region


#Region " IsAutoStarted dependency property "

	Public Shared ReadOnly IsAutoStartedProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(IsAutoStarted), GetType(Boolean), GetType(StartStopOverlayControl))


	''' <summary>
	''' Whether a trigger or a cross-fade starts the action; the mark then applies to a manual start only
	''' and is drawn hollow.
	''' </summary>
	Public Property IsAutoStarted As Boolean
		Get
			Return CBool(GetValue(IsAutoStartedProperty))
		End Get
		Set(value As Boolean)
			SetValue(IsAutoStartedProperty, value)
		End Set
	End Property

#End Region


#Region " ShowPlayFromPennant dependency property "

	Public Shared ReadOnly ShowPlayFromPennantProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(ShowPlayFromPennant), GetType(Boolean), GetType(StartStopOverlayControl),
		New PropertyMetadata(True))


	''' <summary>
	''' Whether the mark is drawn with its pennant; without it, only the line is drawn.
	''' </summary>
	Public Property ShowPlayFromPennant As Boolean
		Get
			Return CBool(GetValue(ShowPlayFromPennantProperty))
		End Get
		Set(value As Boolean)
			SetValue(ShowPlayFromPennantProperty, value)
		End Set
	End Property

#End Region


#Region " IsPlayFromShown read-only dependency property "

	Private Shared ReadOnly IsPlayFromShownPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(IsPlayFromShown), GetType(Boolean), GetType(StartStopOverlayControl),
		New PropertyMetadata(False))


	Public Shared ReadOnly IsPlayFromShownProperty As DependencyProperty = IsPlayFromShownPropertyKey.DependencyProperty


	''' <summary>
	''' Whether there is a mark that lies on the waveform.
	''' </summary>
	Public Property IsPlayFromShown As Boolean
		Get
			Return CBool(GetValue(IsPlayFromShownProperty))
		End Get
		Private Set(value As Boolean)
			SetValue(IsPlayFromShownPropertyKey, value)
		End Set
	End Property

#End Region


#Region " PlayFromGridLength read-only dependency property "

	Private Shared ReadOnly PlayFromGridLengthPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(PlayFromGridLength), GetType(GridLength), GetType(StartStopOverlayControl),
		New PropertyMetadata(New GridLength(0)))


	Public Shared ReadOnly PlayFromGridLengthProperty As DependencyProperty = PlayFromGridLengthPropertyKey.DependencyProperty


	''' <summary>
	''' Distance of the mark from the left edge, for the template.
	''' </summary>
	Public Property PlayFromGridLength As GridLength
		Get
			Return CType(GetValue(PlayFromGridLengthProperty), GridLength)
		End Get
		Private Set(value As GridLength)
			SetValue(PlayFromGridLengthPropertyKey, value)
		End Set
	End Property

#End Region


#Region " IsPlayFromNearEnd read-only dependency property "

	Private Shared ReadOnly IsPlayFromNearEndPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(IsPlayFromNearEnd), GetType(Boolean), GetType(StartStopOverlayControl),
		New PropertyMetadata(False))


	Public Shared ReadOnly IsPlayFromNearEndProperty As DependencyProperty = IsPlayFromNearEndPropertyKey.DependencyProperty


	''' <summary>
	''' Whether the mark is too near the right end for its pennant, which then points left.
	''' </summary>
	Public Property IsPlayFromNearEnd As Boolean
		Get
			Return CBool(GetValue(IsPlayFromNearEndProperty))
		End Get
		Private Set(value As Boolean)
			SetValue(IsPlayFromNearEndPropertyKey, value)
		End Set
	End Property

#End Region


#Region " StartLineGrabMargin read-only dependency property "

	Private Shared ReadOnly StartLineGrabMarginPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(StartLineGrabMargin), GetType(Thickness), GetType(StartStopOverlayControl),
		New PropertyMetadata(New Thickness(0)))


	Public Shared ReadOnly StartLineGrabMarginProperty As DependencyProperty = StartLineGrabMarginPropertyKey.DependencyProperty


	''' <summary>
	''' How far the area where the start line is grabbed reaches beyond the line, as a negative margin.
	''' </summary>
	Public Property StartLineGrabMargin As Thickness
		Get
			Return CType(GetValue(StartLineGrabMarginProperty), Thickness)
		End Get
		Private Set(value As Thickness)
			SetValue(StartLineGrabMarginPropertyKey, value)
		End Set
	End Property

#End Region


#Region " StopLineGrabMargin read-only dependency property "

	Private Shared ReadOnly StopLineGrabMarginPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(StopLineGrabMargin), GetType(Thickness), GetType(StartStopOverlayControl),
		New PropertyMetadata(New Thickness(0)))


	Public Shared ReadOnly StopLineGrabMarginProperty As DependencyProperty = StopLineGrabMarginPropertyKey.DependencyProperty


	''' <summary>
	''' How far the area where the stop line is grabbed reaches beyond the line, as a negative margin.
	''' </summary>
	Public Property StopLineGrabMargin As Thickness
		Get
			Return CType(GetValue(StopLineGrabMarginProperty), Thickness)
		End Get
		Private Set(value As Thickness)
			SetValue(StopLineGrabMarginPropertyKey, value)
		End Set
	End Property

#End Region


#Region " StartGridLength dependency property "

	Public Shared ReadOnly StartGridLengthProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(StartGridLength), GetType(GridLength), GetType(StartStopOverlayControl),
		New FrameworkPropertyMetadata(New GridLength(0), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
									  New PropertyChangedCallback(AddressOf StartGridLengthChanged)))


	Public Property StartGridLength As GridLength
		Get
			Return CType(GetValue(StartGridLengthProperty), GridLength)
		End Get
		Set(value As GridLength)
			SetValue(StartGridLengthProperty, value)
		End Set
	End Property


	Private Shared Sub StartGridLengthChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = CType(obj, StartStopOverlayControl)
		this.StartPosition = ConvertLengthToPosition(this.StartGridLength, this.ActualWidth, this.Duration)
		this.UpdateLineGrabMargins()
	End Sub

#End Region


#Region " StopGridLength dependency property "

	Public Shared ReadOnly StopGridLengthProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(StopGridLength), GetType(GridLength), GetType(StartStopOverlayControl),
		New FrameworkPropertyMetadata(New GridLength(0), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
									  New PropertyChangedCallback(AddressOf StopGridLengthChanged)))


	Public Property StopGridLength As GridLength
		Get
			Return CType(GetValue(StopGridLengthProperty), GridLength)
		End Get
		Set(value As GridLength)
			SetValue(StopGridLengthProperty, value)
		End Set
	End Property


	Private Shared Sub StopGridLengthChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = CType(obj, StartStopOverlayControl)
		this.StopPosition = ConvertLengthToPosition(this.StopGridLength, this.ActualWidth, this.Duration)
		this.UpdateLineGrabMargins()
	End Sub

#End Region


#Region " UI event handlers "

	Private Sub SizeChangedHandler() Handles Me.SizeChanged
		StartPositionChanged(Me, Nothing)
		StopPositionChanged(Me, Nothing)
		UpdatePlayFromMark()
		UpdateLineGrabMargins()
	End Sub

#End Region


#Region " Utility methods "

	Private Shared Function ConvertPositionToLength(pos As TimeSpan, maxPos As TimeSpan, maxSize As Double) As GridLength
		Dim maxMs = maxPos.TotalMilliseconds
		If maxMs = 0 Then Return New GridLength(0)

		Dim sz = pos.TotalMilliseconds / maxMs * maxSize
		Return New GridLength(sz)
	End Function


	Private Shared Function ConvertLengthToPosition(len As GridLength, maxSize As Double, maxPos As TimeSpan) As TimeSpan
		If maxSize = 0 Then Throw New NullReferenceException("Size is zero")
		If len.GridUnitType <> GridUnitType.Pixel Then Throw New ArgumentException("Non-pixel length")

		Dim maxMs = maxPos.TotalMilliseconds
		Dim ms = len.Value / maxSize * maxPos.TotalMilliseconds
		Return TimeSpan.FromMilliseconds(ms)
	End Function


	''' <summary>
	''' Place the mark; hide it when there is none or it lies outside the file.
	''' </summary>
	Private Sub UpdatePlayFromMark()
		Dim pos = PlayFromPosition
		IsPlayFromShown = pos.HasValue AndAlso Duration > TimeSpan.Zero AndAlso
			pos.Value >= TimeSpan.Zero AndAlso pos.Value <= Duration
		PlayFromGridLength = If(IsPlayFromShown, ConvertPositionToLength(pos.Value, Duration, ActualWidth), New GridLength(0))
		IsPlayFromNearEnd = IsPlayFromShown AndAlso ActualWidth > 0 AndAlso ActualWidth - PlayFromGridLength.Value < PennantRoom
	End Sub


	''' <summary>
	''' Widen the areas where the start and stop lines are grabbed: up to <see cref="LineGrabReach"/> on each side,
	''' never out of the waveform, and between the lines only up to the middle, so that the nearer line is grabbed.
	''' </summary>
	Private Sub UpdateLineGrabMargins()
		Dim startLeft = StartGridLength.Value
		Dim stopRight = StopGridLength.Value

		' The played part between the two 1 px lines
		Dim playedWidth = Math.Max(0, ActualWidth - startLeft - stopRight - 2)
		Dim inner = Math.Min(LineGrabReach, playedWidth / 2)
		StartLineGrabMargin = New Thickness(-Math.Min(LineGrabReach, startLeft), 0, -inner, 0)
		StopLineGrabMargin = New Thickness(-inner, 0, -Math.Min(LineGrabReach, stopRight), 0)
	End Sub

#End Region

End Class

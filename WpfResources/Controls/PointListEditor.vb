Imports System.ComponentModel
Imports System.Globalization
Imports Common
Imports PlayerActions


''' <summary>
''' Editing surface for the automation points.
''' </summary>
''' <remarks>
''' A press on a point (or on empty space, adding one) selects that point; <see cref="RemoveSelectedPointCommand"/>
''' removes it. Values run from <see cref="MinimumY"/> at the bottom to 1 at the top.
''' </remarks>
<TemplatePart(Name:="PART_Graph", Type:=GetType(FrameworkElement))>
Public Class PointListEditor
    Inherits ItemsControl

#Region " RemoveSelectedPoint command "

    Public ReadOnly Property RemoveSelectedPointCommand As New DelegateCommand(
        AddressOf RemoveSelectedPointCommandExecuted, AddressOf RemoveSelectedPointCommandCanExecute)


    Private Function RemoveSelectedPointCommandCanExecute(param As Object) As Boolean
        Return SelectedPoint IsNot Nothing
    End Function


    Private Sub RemoveSelectedPointCommandExecuted(param As Object)
        RemovePoint(SelectedPoint)
    End Sub

#End Region


#Region " Duration calculator "

    Private Shared mMaxPosConv As New MaxPositionConverter()

#End Region


#Region " Fields "

    ''' <summary>
    ''' The graph the points are placed on (template part); the editor itself when the template has none.
    ''' </summary>
    Private mGraph As FrameworkElement

#End Region


#Region " MinimumY dependency property "

    Public Shared ReadOnly MinimumYProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(MinimumY), GetType(Double), GetType(PointListEditor),
        New PropertyMetadata(0.0))


    <Category("Common Properties"), Description("The value at the bottom of the graph (0 for a volume, -1 for a position); the top is 1.")>
    Public Property MinimumY As Double
        Get
            Return CDbl(GetValue(MinimumYProperty))
        End Get
        Set(value As Double)
            SetValue(MinimumYProperty, value)
        End Set
    End Property

#End Region


#Region " ZeroSnapDistance dependency property "

    Public Shared ReadOnly ZeroSnapDistanceProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ZeroSnapDistance), GetType(Double), GetType(PointListEditor),
        New PropertyMetadata(0.0))


    <Category("Common Properties"), Description("Within this distance (DIP) of the value 0 a point gets exactly 0; 0 does not snap.")>
    Public Property ZeroSnapDistance As Double
        Get
            Return CDbl(GetValue(ZeroSnapDistanceProperty))
        End Get
        Set(value As Double)
            SetValue(ZeroSnapDistanceProperty, value)
        End Set
    End Property

#End Region


#Region " Position dependency property "

    Public Shared ReadOnly PositionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Position), GetType(TimeSpan), GetType(PointListEditor),
        New PropertyMetadata(TimeSpan.Zero))


    <Category("Common Properties"), Description("The playing position, shown as the played part of the graph.")>
    Public Property Position As TimeSpan
        Get
            Return CType(GetValue(PositionProperty), TimeSpan)
        End Get
        Set(value As TimeSpan)
            SetValue(PositionProperty, value)
        End Set
    End Property

#End Region


#Region " PointToolTipFormat dependency property "

    Public Shared ReadOnly PointToolTipFormatProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PointToolTipFormat), GetType(String), GetType(PointListEditor),
        New PropertyMetadata("Time {0}, value {1:f2}"))


    <Category("Appearance"), Description("Tool tip of a point: {0} is its time (mm:ss.fff, hh:mm:ss.fff from one hour on), {1} its value.")>
    Public Property PointToolTipFormat As String
        Get
            Return CStr(GetValue(PointToolTipFormatProperty))
        End Get
        Set(value As String)
            SetValue(PointToolTipFormatProperty, value)
        End Set
    End Property

#End Region


#Region " GraphStyle dependency property "

    Public Shared ReadOnly GraphStyleProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(GraphStyle), GetType(Style), GetType(PointListEditor),
        New PropertyMetadata(Nothing))


    <Category("Appearance"), Description("Style of the graph under the points.")>
    Public Property GraphStyle As Style
        Get
            Return CType(GetValue(GraphStyleProperty), Style)
        End Get
        Set(value As Style)
            SetValue(GraphStyleProperty, value)
        End Set
    End Property

#End Region


#Region " ReferencePoints dependency property "

    Public Shared ReadOnly ReferencePointsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ReferencePoints), GetType(AutomationPointCollection), GetType(PointListEditor),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))


    <Category("Common Properties"), Description("A curve drawn as a thin line, not edited; shares the time axis.")>
    Public Property ReferencePoints As AutomationPointCollection
        Get
            Return CType(GetValue(ReferencePointsProperty), AutomationPointCollection)
        End Get
        Set(value As AutomationPointCollection)
            SetValue(ReferencePointsProperty, value)
        End Set
    End Property

#End Region


#Region " ReferenceLabel dependency property "

    Public Shared ReadOnly ReferenceLabelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ReferenceLabel), GetType(String), GetType(PointListEditor),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The name of the reference curve.")>
    Public Property ReferenceLabel As String
        Get
            Return CStr(GetValue(ReferenceLabelProperty))
        End Get
        Set(value As String)
            SetValue(ReferenceLabelProperty, value)
        End Set
    End Property

#End Region


#Region " SecondReferencePoints dependency property "

    Public Shared ReadOnly SecondReferencePointsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SecondReferencePoints), GetType(AutomationPointCollection), GetType(PointListEditor),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))


    <Category("Common Properties"), Description("A second curve drawn as a thin line, not edited; shares the time axis.")>
    Public Property SecondReferencePoints As AutomationPointCollection
        Get
            Return CType(GetValue(SecondReferencePointsProperty), AutomationPointCollection)
        End Get
        Set(value As AutomationPointCollection)
            SetValue(SecondReferencePointsProperty, value)
        End Set
    End Property

#End Region


#Region " SecondReferenceLabel dependency property "

    Public Shared ReadOnly SecondReferenceLabelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SecondReferenceLabel), GetType(String), GetType(PointListEditor),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The name of the second reference curve.")>
    Public Property SecondReferenceLabel As String
        Get
            Return CStr(GetValue(SecondReferenceLabelProperty))
        End Get
        Set(value As String)
            SetValue(SecondReferenceLabelProperty, value)
        End Set
    End Property

#End Region


#Region " SelectedPoint read-only dependency property "

    Private Shared ReadOnly SelectedPointPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(SelectedPoint), GetType(AutomationPoint), GetType(PointListEditor),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf SelectedPointChanged)))


    Public Shared ReadOnly SelectedPointProperty As DependencyProperty = SelectedPointPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("The point pressed last; Nothing when it was removed or another list is shown.")>
    Public Property SelectedPoint As AutomationPoint
        Get
            Return CType(GetValue(SelectedPointProperty), AutomationPoint)
        End Get
        Private Set(value As AutomationPoint)
            SetValue(SelectedPointPropertyKey, value)
        End Set
    End Property


    Private Shared Sub SelectedPointChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PointListEditor)

        For Each item In this.Items
            Dim container = TryCast(this.ItemContainerGenerator.ContainerFromItem(item), RelativePositionContainer)

            If container IsNot Nothing Then
                container.IsSelected = item Is args.NewValue
            End If
        Next

        this.RemoveSelectedPointCommand.RaiseCanExecuteChanged()
    End Sub

#End Region


#Region " HasDuration dependency property "

    Public Shared ReadOnly HasDurationProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(HasDuration), GetType(Boolean), GetType(PointListEditor),
        New PropertyMetadata(False, New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))


    <Category("Common Properties"), Description("Whether the duration is defined (if not, use maximum value of points).")>
    Public Property HasDuration As Boolean
        Get
            Return CBool(GetValue(HasDurationProperty))
        End Get
        Set(value As Boolean)
            SetValue(HasDurationProperty, value)
        End Set
    End Property

#End Region


#Region " Duration dependency property "

    Public Shared ReadOnly DurationProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Duration), GetType(TimeSpan), GetType(PointListEditor),
        New PropertyMetadata(InterfaceMapper.GetImplementation(Of IEffectDurationConfiguration)().DefaultDuration,
                             New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))


    <Category("Common Properties"), Description("Defined duration.")>
    Public Property Duration As TimeSpan
        Get
            Return CType(GetValue(DurationProperty), TimeSpan)
        End Get
        Set(value As TimeSpan)
            SetValue(DurationProperty, value)
        End Set
    End Property

#End Region


#Region " NoDurationFactor dependency property "

    Public Shared ReadOnly NoDurationFactorProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(NoDurationFactor), GetType(Double), GetType(PointListEditor),
        New PropertyMetadata(1.0, New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))


    <Category("Common Properties"), Description("Defined duration.")>
    Public Property NoDurationFactor As Double
        Get
            Return CDbl(GetValue(NoDurationFactorProperty))
        End Get
        Set(value As Double)
            SetValue(NoDurationFactorProperty, value)
        End Set
    End Property

#End Region


#Region " DrawingDuration read-only dependency property "

    Private Shared DrawingDurationPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(DrawingDuration), GetType(Double), GetType(PointListEditor),
        New PropertyMetadata(InterfaceMapper.GetImplementation(Of IEffectDurationConfiguration)().DefaultDuration.TotalMilliseconds))


    Public Shared DrawingDurationProperty As DependencyProperty = DrawingDurationPropertyKey.DependencyProperty


    <Category("Appearance"), Description("The duration used to draw and scale, milliseconds")>
    Public Property DrawingDuration As Double
        Get
            Return CType(GetValue(DrawingDurationProperty), Double)
        End Get
        Private Set(value As Double)
            SetValue(DrawingDurationPropertyKey, value)
        End Set
    End Property


    ''' <summary>
    ''' Start calculation from DependencyProperty changed event.
    ''' </summary>
    Private Shared Sub DrawingDurationPropertyDependencyChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PointListEditor)
        this.CalculateDrawingDuration()
    End Sub


    ''' <summary>
    ''' Actual calculation of the duration.
    ''' </summary>
    Private Sub CalculateDrawingDuration()
        Dim points = TryCast(ItemsSource, AutomationPointCollection)

        mMaxPosConv.DefaultMaximum = InterfaceMapper.GetImplementation(Of IEffectDurationConfiguration)().
            DefaultDuration.TotalMilliseconds

        Dim lastXobj = mMaxPosConv.Convert(
            {points, HasDuration, Duration, NoDurationFactor, ReferencePoints, SecondReferencePoints},
            GetType(Double), Nothing, CultureInfo.InvariantCulture)

        If lastXobj Is Binding.DoNothing Then
            ' This covers all 
            Return
        End If

        DrawingDuration = CDbl(lastXobj)
    End Sub

#End Region


#Region " Init and clean-up "

    Shared Sub New()
        ItemsSourceProperty.OverrideMetadata(GetType(PointListEditor),
            New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf DrawingDurationPropertyDependencyChanged)))
    End Sub


    Private Sub InitHandler() Handles Me.Initialized
        Me.AddHandler(RelativePositionContainer.RemovePointEvent, New RoutedEventHandler(AddressOf RemovePointHandler))
        Me.AddHandler(ToolTipService.ToolTipOpeningEvent, New ToolTipEventHandler(AddressOf ToolTipOpeningHandler))
    End Sub


    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()
        mGraph = TryCast(GetTemplateChild("PART_Graph"), FrameworkElement)
    End Sub

#End Region


#Region " ItemsControl overrides "

    Protected Overrides Function GetContainerForItemOverride() As DependencyObject
        Return New RelativePositionContainer()
    End Function


    Protected Overrides Function IsItemItsOwnContainerOverride(item As Object) As Boolean
        Return TypeOf item Is RelativePositionContainer
    End Function


    Protected Overrides Sub PrepareContainerForItemOverride(element As DependencyObject, item As Object)
        MyBase.PrepareContainerForItemOverride(element, item)

        Dim container = TryCast(element, RelativePositionContainer)

        If container IsNot Nothing Then
            container.IsSelected = item Is SelectedPoint
        End If
    End Sub


    ''' <summary>
    ''' Another list is shown: nothing is selected.
    ''' </summary>
    Protected Overrides Sub OnItemsSourceChanged(oldValue As IEnumerable, newValue As IEnumerable)
        MyBase.OnItemsSourceChanged(oldValue, newValue)
        SelectedPoint = Nothing
    End Sub


    ''' <summary>
    ''' The selected point was removed: nothing is selected.
    ''' </summary>
    Protected Overrides Sub OnItemsChanged(args As Specialized.NotifyCollectionChangedEventArgs)
        MyBase.OnItemsChanged(args)

        If SelectedPoint IsNot Nothing AndAlso Not Items.Contains(SelectedPoint) Then
            SelectedPoint = Nothing
        End If
    End Sub

#End Region


#Region " Mouse events handlers: add, move, remove "

    Private mMoveOngoing As Boolean = False


    Private mMovingAutoPoint As AutomationPoint


    Private mMouseEnterCoords As Point


    ''' <summary>
    ''' Set original tooltip coordinates.
    ''' </summary>
    Private Sub SetTooltipOrigin(args As MouseEventArgs)
        mMouseEnterCoords = args.GetPosition(Me)
    End Sub


    ''' <summary>
    ''' Show or hide the tooltip for the event's OriginalSource.
    ''' </summary>
    ''' <remarks>The ToolTip must be an explicitly created ToolTip object.</remarks>
    Private Sub ShowElementTooltip(args As MouseEventArgs, isShown As Boolean)
        Dim elem = TryCast(args.OriginalSource, FrameworkElement)
        Dim tt = TryCast(elem?.ToolTip, ToolTip)
        If tt IsNot Nothing Then
            If isShown Then
                Dim mouseCoord = args.GetPosition(Me) - mMouseEnterCoords
                SetPointToolTip(tt, elem)
                tt.IsOpen = True
                tt.HorizontalOffset = mouseCoord.X
                tt.VerticalOffset = mouseCoord.Y
            Else
                tt.IsOpen = False
            End If
        End If
    End Sub


    ''' <summary>
    ''' Click on an empty place results in adding an element.
    ''' Click on an existing element starts moving.
    ''' </summary>
    Private Sub MouseLeftDownHandler(sender As Object, args As MouseButtonEventArgs) Handles Me.MouseLeftButtonDown
        Dim curPos = args.GetPosition(Graph)
        Dim elem = FindVisualParent(Of RelativePositionContainer)(CType(args.OriginalSource, DependencyObject))

        If elem Is Nothing Then
            ' Add a new point
            mMovingAutoPoint = AddPoint(curPos)
        Else
            Dim curAutoPoint = TryCast(elem.DataContext, AutomationPoint)
            If curAutoPoint Is Nothing Then Return
            mMovingAutoPoint = curAutoPoint
        End If

        If mMovingAutoPoint Is Nothing Then Return

        SelectedPoint = mMovingAutoPoint
        SetTooltipOrigin(args)
        ShowElementTooltip(args, True)
        mMoveOngoing = True
        args.Handled = True
    End Sub


    Private Sub MouseMoveHandler(sender As Object, args As MouseEventArgs) Handles Me.MouseMove
        If Not mMoveOngoing Then Return

        ShowElementTooltip(args, True)
        Dim curPos = args.GetPosition(Graph)
        mMovingAutoPoint.X = ConvertCanvasXToPoint(curPos.X)
        mMovingAutoPoint.Y = CSng(ConvertCanvasYToPoint(curPos.Y))
        args.Handled = True
    End Sub


    Private Sub MouseLeftUpHandler(sender As Object, args As MouseButtonEventArgs) Handles Me.MouseLeftButtonUp
        If Not mMoveOngoing Then Return
        mMoveOngoing = False

        ShowElementTooltip(args, False)
        Dim curPos = args.GetPosition(Graph)
        mMovingAutoPoint.X = ConvertCanvasXToPoint(curPos.X)
        mMovingAutoPoint.Y = CSng(ConvertCanvasYToPoint(curPos.Y))
        CalculateDrawingDuration()
        args.Handled = True
    End Sub


    ''' <summary>
    ''' Mouse entered - remember the enter coordinates.
    ''' </summary>
    Private Sub MouseEnterHandler(sender As Object, args As MouseEventArgs) Handles Me.MouseEnter
        SetTooltipOrigin(args)
        args.Handled = True
    End Sub


    Private Sub MouseLeaveHandler(sender As Object, args As MouseEventArgs) Handles Me.MouseLeave
        mMoveOngoing = False
        ShowElementTooltip(args, False)
        args.Handled = True
    End Sub


    ''' <summary>
    ''' Handles RemovePoint event sent from the container.
    ''' </summary>
    Private Sub RemovePointHandler(sender As Object, args As RoutedEventArgs)
        Dim targs = CType(args, RemovePointEventArgs)
        RemovePoint(targs.PointToRemove)
        targs.Handled = True
    End Sub


    ''' <summary>
    ''' A point's tool tip is about to open on hover: give it the point's time and value.
    ''' </summary>
    ''' <remarks>Must not be handled: a handled event cancels the tool tip.</remarks>
    Private Sub ToolTipOpeningHandler(sender As Object, args As ToolTipEventArgs)
        Dim elem = TryCast(args.OriginalSource, FrameworkElement)
        Dim tt = TryCast(elem?.ToolTip, ToolTip)

        If tt IsNot Nothing Then
            SetPointToolTip(tt, elem)
        End If
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The value at a vertical position of the graph (0 at the top): from 1 at the top to the minimum at the bottom,
    ''' rounded to 0.01; within the snap distance of the value 0 exactly 0.
    ''' </summary>
    Public Shared Function ConvertCanvasYToValue(
        canvasY As Double, height As Double, minimumY As Double, zeroSnapDistance As Double
    ) As Double

        If height <= 0 OrElse minimumY >= 1 Then Return 0

        Dim zeroY = height / (1 - minimumY)
        If zeroSnapDistance > 0 AndAlso Math.Abs(canvasY - zeroY) <= zeroSnapDistance Then Return 0

        Return 1 - ConvertCanvasToPoint(canvasY, height, 1 - minimumY, 2)
    End Function


    ''' <summary>
    ''' The tool tip text of a point in the given format: {0} is its time as the editor's time fields show it, {1} its
    ''' value.
    ''' </summary>
    Public Shared Function FormatPointToolTip(format As String, point As AutomationPoint) As String
        Dim time = TimeSpanFormatConverter.TimeSpanToString(TimeSpan.FromMilliseconds(point.X), Nothing)
        Return String.Format(CultureInfo.CurrentCulture, format, time, point.Y)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Convert canvas coordinate to point coordinate.
    ''' </summary>
    ''' <param name="canvasCoord">Coordinate on the canvas</param>
    ''' <param name="canvasSize">Maximum coordinate on the canvas</param>
    ''' <param name="outputSize">Maximum output coordinate</param>
    ''' <param name="precision">The number of decimal points in the result</param>
    ''' <returns>Converter and rounded coordinate</returns>
    Private Shared Function ConvertCanvasToPoint(
        canvasCoord As Double, canvasSize As Double,
        outputSize As Double, precision As Integer
    ) As Double

        ' Limit by the given borders
        If canvasCoord > canvasSize Then
            canvasCoord = canvasSize
        ElseIf canvasCoord < 0 Then
            canvasCoord = 0
        End If

        ' Relative conversion
        Dim outCoord = canvasCoord / canvasSize * outputSize

        ' Rounding
        If precision < 0 Then
            Dim scaled = outCoord / Math.Pow(10, -precision)
            Return Math.Round(scaled) * Math.Pow(10, -precision)
        Else
            Return Math.Round(outCoord, precision)
        End If
    End Function


    ''' <summary>
    ''' A set of predefined arguments for X coordinate conversion.
    ''' </summary>
    Private Function ConvertCanvasXToPoint(canvasX As Double) As Double
        Return ConvertCanvasToPoint(canvasX, Graph.ActualWidth, DrawingDuration, -1)
    End Function


    ''' <summary>
    ''' A set of predefined arguments for Y coordinate conversion.
    ''' </summary>
    Private Function ConvertCanvasYToPoint(canvasY As Double) As Double
        Return ConvertCanvasYToValue(canvasY, Graph.ActualHeight, MinimumY, ZeroSnapDistance)
    End Function


    ''' <summary>
    ''' The element the points are placed on: mouse positions are measured against it.
    ''' </summary>
    Private ReadOnly Property Graph As FrameworkElement
        Get
            Return If(mGraph, Me)
        End Get
    End Property


    ''' <summary>
    ''' Remove the point from the list; the time axis may get shorter.
    ''' </summary>
    Private Sub RemovePoint(point As AutomationPoint)
        Dim points = TryCast(ItemsSource, AutomationPointCollection)
        If points Is Nothing OrElse point Is Nothing Then Return

        points.Remove(point)
        CalculateDrawingDuration()
    End Sub


    ''' <summary>
    ''' Fill a point's tool tip from the element's point.
    ''' </summary>
    Private Sub SetPointToolTip(tt As ToolTip, elem As FrameworkElement)
        Dim point = TryCast(elem.DataContext, AutomationPoint)

        If point IsNot Nothing AndAlso PointToolTipFormat IsNot Nothing Then
            tt.Content = FormatPointToolTip(PointToolTipFormat, point)
        End If
    End Sub


    ''' <summary>
    ''' Add a new automation point at the given coordinates.
    ''' </summary>
    ''' <remarks>
    ''' The coordinates are rounded to integer milliseconds and 0.00 for volume.
    ''' The Y coordinate is reversed.
    ''' </remarks>
    Private Function AddPoint(coords As Point) As AutomationPoint
        Dim points = TryCast(ItemsSource, AutomationPointCollection)
        Dim relX = ConvertCanvasXToPoint(coords.X)
        Dim relY = CSng(ConvertCanvasYToPoint(coords.Y))
        Dim ap = New AutomationPoint(relX, relY)
        points.Add(ap)
        Return ap
    End Function

#End Region

End Class

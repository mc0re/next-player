Imports System.ComponentModel
Imports AudioPlayerLibrary
Imports PlayerActions


''' <summary>
''' Custom control for displaying and editing PlayerAction.
''' </summary>
Public Class PlayerActionControl
	Inherits ContentControl

#Region " Action dependency property "

	Public Shared ReadOnly ActionProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Action), GetType(IPlayerAction), GetType(PlayerActionControl),
		New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf ActionChanged)))


	<Category("Common Properties"), Description("Action being shown and edited")>
	Public Property Action As IPlayerAction
		Get
			Return CType(GetValue(ActionProperty), IPlayerAction)
		End Get
		Set(value As IPlayerAction)
			SetValue(ActionProperty, value)
		End Set
	End Property


	Private Shared Sub ActionChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		CType(obj, PlayerActionControl).KeepsContentHeight =
			TypeOf args.NewValue Is PlayerActionFile OrElse TypeOf args.NewValue Is PlayerActionPanningAutomation
	End Sub

#End Region


#Region " ActionHeaderText dependency property "

	Public Shared ReadOnly ActionHeaderTextProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(ActionHeaderText), GetType(String), GetType(PlayerActionControl))


	<Category("Appearance"), Description("Text, related to the action being shown")>
	Public Property ActionHeaderText As String
		Get
			Return CStr(GetValue(ActionHeaderTextProperty))
		End Get
		Set(value As String)
			SetValue(ActionHeaderTextProperty, value)
		End Set
	End Property

#End Region


#Region " KeepsContentHeight read-only dependency property "

	Private Shared ReadOnly KeepsContentHeightPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(KeepsContentHeight), GetType(Boolean), GetType(PlayerActionControl),
		New PropertyMetadata(False))


	Public Shared ReadOnly KeepsContentHeightProperty As DependencyProperty = KeepsContentHeightPropertyKey.DependencyProperty


	''' <summary>
	''' Whether the editor keeps the height its content needs and scrolls when the room is short, instead of
	''' squeezing it: True for a file action, whose waveform must stay visible, and for a panning effect, whose graph
	''' needs room for both halves.
	''' </summary>
	<Category("Layout"), Description("Whether the editor scrolls instead of squeezing its content")>
	Public Property KeepsContentHeight As Boolean
		Get
			Return CBool(GetValue(KeepsContentHeightProperty))
		End Get
		Private Set(value As Boolean)
			SetValue(KeepsContentHeightPropertyKey, value)
		End Set
	End Property

#End Region


#Region " RequiredHeight read-only dependency property "

	Private Shared ReadOnly RequiredHeightPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(RequiredHeight), GetType(Double), GetType(PlayerActionControl),
		New PropertyMetadata(0.0))


	Public Shared ReadOnly RequiredHeightProperty As DependencyProperty = RequiredHeightPropertyKey.DependencyProperty


	''' <summary>
	''' Height the content needs; 0 unless the editor is measured without a height limit (in a scroll viewer).
	''' </summary>
	<Category("Layout"), Description("Height the content needs")>
	Public Property RequiredHeight As Double
		Get
			Return CDbl(GetValue(RequiredHeightProperty))
		End Get
		Private Set(value As Double)
			SetValue(RequiredHeightPropertyKey, value)
		End Set
	End Property

#End Region


#Region " Overrides "

	''' <summary>
	''' Remember the height of the content when it is measured without a height limit.
	''' </summary>
	Protected Overrides Function MeasureOverride(constraint As Size) As Size
		Dim desired = MyBase.MeasureOverride(constraint)
		RequiredHeight = If(Double.IsPositiveInfinity(constraint.Height), desired.Height, 0.0)

		Return desired
	End Function

#End Region

End Class

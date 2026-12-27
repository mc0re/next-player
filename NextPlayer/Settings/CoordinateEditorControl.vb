Imports System.ComponentModel


Public Class CoordinateEditorControl
	Inherits Control

#Region " Label dependency property "

	Public Shared ReadOnly LabelProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Label), GetType(String), GetType(CoordinateEditorControl))


	<Description("Coordinate name")>
	Public Property Label As String
		Get
			Return CStr(GetValue(LabelProperty))
		End Get
		Set(value As String)
			SetValue(LabelProperty, value)
		End Set
	End Property

#End Region


#Region " Value dependency property "

	Public Shared ReadOnly ValueProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Value), GetType(Single), GetType(CoordinateEditorControl),
		New FrameworkPropertyMetadata(0.0F, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))


	<Description("Coordinate value")>
	Public Property Value As Single
		Get
			Return CSng(GetValue(ValueProperty))
		End Get
		Set(value As Single)
			SetValue(ValueProperty, value)
		End Set
	End Property

#End Region


#Region " CanBeNegative dependency property "

	Public Shared ReadOnly CanBeNegativeProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(CanBeNegative), GetType(Boolean), GetType(CoordinateEditorControl))


	<Description("Coordinate value")>
	Public Property CanBeNegative As Boolean
		Get
			Return CBool(GetValue(CanBeNegativeProperty))
		End Get
		Set(value As Boolean)
			SetValue(CanBeNegativeProperty, value)
		End Set
	End Property

#End Region


#Region " Unit dependency property "

	Public Shared ReadOnly UnitProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Unit), GetType(String), GetType(CoordinateEditorControl), New PropertyMetadata("m"))


	<Description("Unit shown after the value")>
	Public Property Unit As String
		Get
			Return CStr(GetValue(UnitProperty))
		End Get
		Set(value As String)
			SetValue(UnitProperty, value)
		End Set
	End Property

#End Region


#Region " Minimum dependency property "

	Public Shared ReadOnly MinimumProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Minimum), GetType(Double), GetType(CoordinateEditorControl), New PropertyMetadata(0.0))


	<Description("Lowest value of the spinner")>
	Public Property Minimum As Double
		Get
			Return CDbl(GetValue(MinimumProperty))
		End Get
		Set(value As Double)
			SetValue(MinimumProperty, value)
		End Set
	End Property

#End Region


#Region " Maximum dependency property "

	Public Shared ReadOnly MaximumProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Maximum), GetType(Double), GetType(CoordinateEditorControl),
		New PropertyMetadata(CDbl(Single.MaxValue)))


	<Description("Highest value of the spinner")>
	Public Property Maximum As Double
		Get
			Return CDbl(GetValue(MaximumProperty))
		End Get
		Set(value As Double)
			SetValue(MaximumProperty, value)
		End Set
	End Property

#End Region


#Region " Increment dependency property "

	Public Shared ReadOnly IncrementProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Increment), GetType(Double), GetType(CoordinateEditorControl), New PropertyMetadata(0.1))


	<Description("Step of the spinner")>
	Public Property Increment As Double
		Get
			Return CDbl(GetValue(IncrementProperty))
		End Get
		Set(value As Double)
			SetValue(IncrementProperty, value)
		End Set
	End Property

#End Region


#Region " Note dependency property "

	Public Shared ReadOnly NoteProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Note), GetType(String), GetType(CoordinateEditorControl), New PropertyMetadata(Nothing))


	<Description("Explanation shown by the info mark; no mark without it")>
	Public Property Note As String
		Get
			Return CStr(GetValue(NoteProperty))
		End Get
		Set(value As String)
			SetValue(NoteProperty, value)
		End Set
	End Property

#End Region

End Class

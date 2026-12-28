Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media
Imports Common


Public Enum EditModes
	Hide
	[ReadOnly]
	Edit
End Enum


''' <summary>
''' Shows a colour, or edits it with the toolkit's colour picker; "OK" and "Cancel" are added to the picker's pop-up.
''' A colour is dragged from one box to another to copy it (<see cref="ColorDragRules"/>).
''' </summary>
Public Class ColorEditorControl
	Inherits Control

#Region " Accept command "

	''' <summary>
	''' Close the pop-up and keep the colour.
	''' </summary>
	Public Property AcceptCommand As New DelegateCommand(AddressOf AcceptCommandExecuted)


	Private Sub AcceptCommandExecuted(param As Object)
		ClosePopup()
	End Sub

#End Region


#Region " Cancel command "

	''' <summary>
	''' Close the pop-up and put back the colour it opened with.
	''' </summary>
	Public Property CancelCommand As New DelegateCommand(AddressOf CancelCommandExecuted)


	Private Sub CancelCommandExecuted(param As Object)
		SetCurrentValue(EditedColorProperty, mOpeningColor)
		ClosePopup()
	End Sub

#End Region


#Region " Constants "

	Private Const PickerPartName = "PART_ColorPicker"


	''' <summary>
	''' Part names of the toolkit's ColorPicker template.
	''' </summary>
	Private Const PopupPartName = "PART_ColorPickerPalettePopup"

	Private Const ToggleButtonPartName = "PART_ColorPickerToggleButton"


	''' <summary>
	''' Key of the template of the button row: a ControlTemplate whose data context is this control.
	''' </summary>
	Private Const ButtonRowTemplateKey = "ColorPopupButtonRowTemplate"

#End Region


#Region " Fields "

	Private mPicker As Control


	Private WithEvents mPopup As Popup


	''' <summary>
	''' The panel put into the pop-up: the button row under the toolkit's tabs.
	''' </summary>
	Private WithEvents mPopupPanel As DockPanel


	''' <summary>
	''' The colour when the pop-up opened.
	''' </summary>
	Private mOpeningColor As Color


	''' <summary>
	''' The box a colour is being dragged from; Nothing while no drag runs.
	''' </summary>
	Private Shared mDragSource As ColorEditorControl


	''' <summary>
	''' Where the left button was pressed on the box; Nothing while no drag can start.
	''' </summary>
	Private mDragStart As Point?

#End Region


#Region " EditedColor dependency property "

	Public Shared ReadOnly EditedColorProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(EditedColor), GetType(Color), GetType(ColorEditorControl),
		New FrameworkPropertyMetadata(Colors.White, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))


	<Category("Common Properties"), Description("Color to edit")>
	Public Property EditedColor As Color
		Get
			Return CType(GetValue(EditedColorProperty), Color)
		End Get
		Set(value As Color)
			SetValue(EditedColorProperty, value)
		End Set
	End Property

#End Region


#Region " EditMode dependency property "

	Public Shared ReadOnly EditModeProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(EditMode), GetType(EditModes), GetType(ColorEditorControl),
		New PropertyMetadata(EditModes.Edit))


	<Category("Common Properties"), Description("How the colour is presented")>
	Public Property EditMode As EditModes
		Get
			Return CType(GetValue(EditModeProperty), EditModes)
		End Get
		Set(value As EditModes)
			SetValue(EditModeProperty, value)
		End Set
	End Property

#End Region


#Region " Description dependency property "

	Public Shared ReadOnly DescriptionProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Description), GetType(String), GetType(ColorEditorControl))


	<Category("Common Properties"), Description("Colour short description for tooltip")>
	Public Property Description As String
		Get
			Return CStr(GetValue(DescriptionProperty))
		End Get
		Set(value As String)
			SetValue(DescriptionProperty, value)
		End Set
	End Property

#End Region


#Region " IsDropTarget read-only dependency property "

	Private Shared ReadOnly IsDropTargetPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(IsDropTarget), GetType(Boolean), GetType(ColorEditorControl),
		New PropertyMetadata(False))


	Public Shared ReadOnly IsDropTargetProperty As DependencyProperty = IsDropTargetPropertyKey.DependencyProperty


	<Category("Common Properties"), Description("Whether a colour dragged from another box is over this one and can be dropped")>
	Public Property IsDropTarget As Boolean
		Get
			Return CBool(GetValue(IsDropTargetProperty))
		End Get
		Private Set(value As Boolean)
			SetValue(IsDropTargetPropertyKey, value)
		End Set
	End Property

#End Region


#Region " Init and clean-up "

	Public Sub New()
		AllowDrop = True
	End Sub


	Public Overrides Sub OnApplyTemplate()
		MyBase.OnApplyTemplate()

		mPopup = Nothing
		mPopupPanel = Nothing
		mPicker = TryCast(GetTemplateChild(PickerPartName), Control)
		If mPicker Is Nothing Then Return

		mPicker.ApplyTemplate()
		mPopup = TryCast(mPicker.Template?.FindName(PopupPartName, mPicker), Popup)
		AddButtonRow()
	End Sub

#End Region


#Region " Event listeners "

	Private Sub PopupOpenedHandler(sender As Object, args As EventArgs) Handles mPopup.Opened
		mOpeningColor = EditedColor
	End Sub


	''' <summary>
	''' Esc anywhere in the pop-up cancels; the toolkit's own Esc only works with the focus on the picker.
	''' </summary>
	Private Sub PopupPanelPreviewKeyDownHandler(sender As Object, args As KeyEventArgs) Handles mPopupPanel.PreviewKeyDown
		If args.Key <> Key.Escape Then Return

		args.Handled = True
		CancelCommand.Execute(Nothing)
	End Sub

#End Region


#Region " Drag and drop "

	''' <summary>
	''' A press on the box may start a drag; the swatch still gets the press, so a click opens the picker.
	''' </summary>
	Protected Overrides Sub OnPreviewMouseLeftButtonDown(e As MouseButtonEventArgs)
		MyBase.OnPreviewMouseLeftButtonDown(e)
		mDragStart = Nothing
		If EditMode = EditModes.Hide OrElse (mPopup IsNot Nothing AndAlso mPopup.IsOpen) Then Return

		' Presses in the pop-up come here too: they belong to the picker
		Dim pressed = TryCast(e.OriginalSource, Visual)
		If pressed Is Nothing OrElse Not IsAncestorOf(pressed) Then Return

		mDragStart = e.GetPosition(Me)
	End Sub


	''' <summary>
	''' Start the drag once the mouse has moved beyond the system's drag distance with the button down.
	''' </summary>
	Protected Overrides Sub OnPreviewMouseMove(e As MouseEventArgs)
		MyBase.OnPreviewMouseMove(e)
		If mDragStart Is Nothing Then Return

		If e.LeftButton <> MouseButtonState.Pressed Then
			mDragStart = Nothing
			Return
		End If

		If Not ColorDragRules.IsDragMove(mDragStart.Value, e.GetPosition(Me), SystemParameters.MinimumHorizontalDragDistance,
										 SystemParameters.MinimumVerticalDragDistance) Then Return

		mDragStart = Nothing
		DragColor()
	End Sub


	Protected Overrides Sub OnPreviewMouseLeftButtonUp(e As MouseButtonEventArgs)
		MyBase.OnPreviewMouseLeftButtonUp(e)
		mDragStart = Nothing
	End Sub


	Protected Overrides Sub OnDragEnter(e As DragEventArgs)
		MyBase.OnDragEnter(e)
		ShowDropEffect(e)
	End Sub


	Protected Overrides Sub OnDragOver(e As DragEventArgs)
		MyBase.OnDragOver(e)
		ShowDropEffect(e)
	End Sub


	''' <summary>
	''' Also raised when the mouse moves between parts of the box; the next part's <c>DragEnter</c> follows at once.
	''' </summary>
	Protected Overrides Sub OnDragLeave(e As DragEventArgs)
		MyBase.OnDragLeave(e)
		IsDropTarget = False
		e.Handled = True
	End Sub


	Protected Overrides Sub OnDrop(e As DragEventArgs)
		MyBase.OnDrop(e)
		IsDropTarget = False
		e.Effects = If(DropColor(e.Data), DragDropEffects.Copy, DragDropEffects.None)
		e.Handled = True
	End Sub

#End Region


#Region " API "

	''' <summary>
	''' Take the colour of another box dropped here, alpha included, the way a change in the picker does.
	''' </summary>
	''' <returns>False when <paramref name="data"/> holds no colour of a box, or this box cannot take it: the drag started
	''' here, or the box does not edit its colour.</returns>
	Public Function DropColor(data As IDataObject) As Boolean
		If ColorDragRules.GetDropEffect(data, mDragSource Is Me, EditMode = EditModes.Edit) = DragDropEffects.None Then Return False

		Dim dropped = ColorDragRules.GetColor(data)
		If dropped Is Nothing Then Return False

		SetCurrentValue(EditedColorProperty, dropped.Value)
		Return True
	End Function

#End Region


#Region " Utility "

	''' <summary>
	''' Copy cursor and highlight while a colour of another box is over an editable box; "no" cursor otherwise.
	''' </summary>
	Private Sub ShowDropEffect(e As DragEventArgs)
		e.Effects = ColorDragRules.GetDropEffect(e.Data, mDragSource Is Me, EditMode = EditModes.Edit)
		IsDropTarget = e.Effects <> DragDropEffects.None
		e.Handled = True
	End Sub


	''' <summary>
	''' Drag the colour of this box; returns when it was dropped or the drag was given up.
	''' </summary>
	Private Sub DragColor()
		' The swatch captured the mouse on the press; without the capture it does not open the picker on the release
		Mouse.Capture(Nothing)
		mDragSource = Me

		Try
			DragDrop.DoDragDrop(Me, ColorDragRules.CreateData(EditedColor), DragDropEffects.Copy)
		Finally
			mDragSource = Nothing
		End Try
	End Sub

	''' <summary>
	''' Put the button row under the tabs of the toolkit's pop-up, inside its frame.
	''' </summary>
	''' <remarks>Without the expected parts (another toolkit version) the pop-up stays as it is.</remarks>
	Private Sub AddButtonRow()
		Dim frame = TryCast(mPopup?.Child, Decorator)
		Dim rowTemplate = TryCast(TryFindResource(ButtonRowTemplateKey), ControlTemplate)
		If frame?.Child Is Nothing OrElse rowTemplate Is Nothing Then Return

		Dim tabs = frame.Child
		frame.Child = Nothing

		Dim buttonRow As New Control With {
			.Template = rowTemplate,
			.DataContext = Me,
			.Focusable = False,
			.IsTabStop = False
		}
		DockPanel.SetDock(buttonRow, Dock.Bottom)

		mPopupPanel = New DockPanel()
		mPopupPanel.Children.Add(buttonRow)
		mPopupPanel.Children.Add(tabs)
		frame.Child = mPopupPanel
	End Sub


	''' <summary>
	''' Close the pop-up through its binding to the picker and give the focus back to the swatch.
	''' </summary>
	Private Sub ClosePopup()
		If mPopup Is Nothing Then Return

		mPopup.SetCurrentValue(Popup.IsOpenProperty, False)
		TryCast(mPicker.Template?.FindName(ToggleButtonPartName, mPicker), UIElement)?.Focus()
	End Sub

#End Region

End Class

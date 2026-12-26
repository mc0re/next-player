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


#Region " Init and clean-up "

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


#Region " Utility "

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

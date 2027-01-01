Imports System.ComponentModel
Imports AudioChannelLibrary
Imports Common


Public Class ChannelLinkEditorWindow
	Inherits Window

#Region " Constants "

	''' <summary>
	''' Name of the field for the maximum number of inputs in the link template.
	''' </summary>
	Private Const MaxInputsFieldName = "MaxInputsField"

#End Region


#Region " DeleteLinkCommand dependency property "

	Public Shared ReadOnly DeleteLinkCommandProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(DeleteLinkCommand), GetType(ICommand), GetType(ChannelLinkEditorWindow))


	<Category("Common Properties"), Description("Command used to delete the link. Parameter is the link to delete.")>
	Public Property DeleteLinkCommand As ICommand
		Get
			Return CType(GetValue(DeleteLinkCommandProperty), ICommand)
		End Get
		Set(value As ICommand)
			SetValue(DeleteLinkCommandProperty, value)
		End Set
	End Property

#End Region


#Region " Link dependency property "

	Public Shared ReadOnly LinkProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(Link), GetType(IChannelLink), GetType(ChannelLinkEditorWindow))


	<Category("Common Properties"), Description("Link object to edit")>
	Public Property Link As IChannelLink
		Get
			Return CType(GetValue(LinkProperty), IChannelLink)
		End Get
		Set(value As IChannelLink)
			SetValue(LinkProperty, value)
		End Set
	End Property

#End Region


#Region " LogicalChannel dependency property "

	Public Shared ReadOnly LogicalChannelProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(LogicalChannel), GetType(IChannel), GetType(ChannelLinkEditorWindow))


	<Category("Common Properties"), Description("Logical channel of the link: number and description")>
	Public Property LogicalChannel As IChannel
		Get
			Return CType(GetValue(LogicalChannelProperty), IChannel)
		End Get
		Set(value As IChannel)
			SetValue(LogicalChannelProperty, value)
		End Set
	End Property

#End Region


#Region " PhysicalChannel dependency property "

	Public Shared ReadOnly PhysicalChannelProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(PhysicalChannel), GetType(IChannel), GetType(ChannelLinkEditorWindow))


	<Category("Common Properties"), Description("Physical channel of the link: number and description")>
	Public Property PhysicalChannel As IChannel
		Get
			Return CType(GetValue(PhysicalChannelProperty), IChannel)
		End Get
		Set(value As IChannel)
			SetValue(PhysicalChannelProperty, value)
		End Set
	End Property

#End Region


#Region " LinkEditorTemplate dependency property "

	Public Shared ReadOnly LinkEditorTemplateProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(LinkEditorTemplate), GetType(DataTemplate), GetType(ChannelLinkEditorWindow))


	<Category("Common Properties"), Description("DataTemplate for channel link in editor window")>
	Public Property LinkEditorTemplate As DataTemplate
		Get
			Return CType(GetValue(LinkEditorTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(LinkEditorTemplateProperty, value)
		End Set
	End Property

#End Region


#Region " Init and clean-up "

	Public Sub New()
		InitializeComponent()

		' The field is in the link template, which has no code of its own
		[AddHandler](Xceed.Wpf.Toolkit.IntegerUpDown.ValueChangedEvent,
					 New RoutedPropertyChangedEventHandler(Of Object)(AddressOf InputsFieldChangedHandler))
	End Sub

#End Region


#Region " Command handlers "

	Private Sub CloseDialogClick(sender As Object, e As RoutedEventArgs)
		Close()
	End Sub


	Private Sub DeleteLinkClick(sender As Object, e As RoutedEventArgs)
		DeleteLinkCommand.Execute(Link)
		Close()
	End Sub

#End Region


#Region " Event listeners "

	''' <summary>
	''' The user changed "Maximum number of inputs" (the binding does not write it back itself): a lower number that
	''' removes changed mapping rows is set only after the question.
	''' </summary>
	Private Sub InputsFieldChangedHandler(sender As Object, args As RoutedPropertyChangedEventArgs(Of Object))
		Dim field = TryCast(args.OriginalSource, Xceed.Wpf.Toolkit.IntegerUpDown)
		Dim lnk = TryCast(Link, AudioChannelLink)
		If field Is Nothing OrElse field.Name <> MaxInputsFieldName OrElse lnk Is Nothing Then Return
		If Not field.Value.HasValue OrElse field.Value.Value = lnk.MaxInputs Then Return

		' The question is a modal window: not inside the field's own change
		Dispatcher.BeginInvoke(New Action(Sub() ApplyMaxInputs(field, lnk)))
	End Sub

#End Region


#Region " Utility "

	''' <summary>
	''' Set the field's number on the link; the field shows the link's number again when the rows are kept.
	''' </summary>
	Private Sub ApplyMaxInputs(field As Xceed.Wpf.Toolkit.IntegerUpDown, lnk As AudioChannelLink)
		Dim value = field.Value

		If value.HasValue AndAlso value.Value <> lnk.MaxInputs Then
			MappingRowsRules.SetMaxInputs(lnk, value.Value, AddressOf AskToRemoveRows)
		End If

		BindingOperations.GetBindingExpression(field, Xceed.Wpf.Toolkit.IntegerUpDown.ValueProperty)?.UpdateTarget()
	End Sub


	''' <summary>
	''' Ask whether to remove the mapping rows; Enter keeps them.
	''' </summary>
	''' <remarks>
	''' The window may be closed already when the field lost the focus to "Close": the settings window owns the question
	''' then.
	''' </remarks>
	Private Function AskToRemoveRows(question As String) As Boolean
		Dim dlg As New ContentModifiedWindow(If(IsVisible, Me, Owner)) With {
			.Message = question,
			.SaveCaption = "Remove",
			.SaveToolTip = "Remove the mapping rows and lower the number",
			.IsDiscardShown = False,
			.IsSaveDefault = False,
			.CancelToolTip = "Keep the mapping rows and the number"
		}
		dlg.ShowDialog()

		Return dlg.DialogResult.GetValueOrDefault()
	End Function

#End Region

End Class

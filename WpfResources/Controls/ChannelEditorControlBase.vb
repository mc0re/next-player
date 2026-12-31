Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media
Imports Common


''' <summary>
''' Base class for channel-based editor, non-generic to be used in XAML.
''' </summary>
Public MustInherit Class ChannelEditorControlBase
	Inherits Control

#Region " Constants "

	''' <summary>
	''' The header of the physical table in the template: the switches lie over it, the lanes end at it.
	''' </summary>
	Private Const PhysicalHeaderPartName = "PART_PhysicalHeader"


	''' <summary>
	''' The list of physical rows in the template.
	''' </summary>
	Private Const PhysicalRowsPartName = "PART_PhysicalRows"

#End Region


#Region " Fields "

	Private mIsFollowingLayout As Boolean

#End Region


#Region " IsReadOnly attached dependency property "

	Public Shared ReadOnly IsReadOnlyProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(IsReadOnly), GetType(Boolean),
		GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(False, FrameworkPropertyMetadataOptions.Inherits))


	<Category("Common Properties"), Description("Whether the channel configurations are read-only")>
	Public Property IsReadOnly As Boolean
		Get
			Return CBool(GetValue(IsReadOnlyProperty))
		End Get
		Set(value As Boolean)
			SetValue(IsReadOnlyProperty, value)
		End Set
	End Property


	Public Shared Sub SetIsReadOnly(element As UIElement, value As Boolean)
		element.SetValue(IsReadOnlyProperty, value)
	End Sub


	Public Shared Function GetIsReadOnly(element As UIElement) As Boolean
		Return CBool(element.GetValue(IsReadOnlyProperty))
	End Function

#End Region


#Region " LogicalChannels dependency property "

	Public Shared ReadOnly LogicalChannelsProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(LogicalChannels), GetType(ICollection),
		GetType(ChannelEditorControlBase))


	<Category("Common Properties"), Description("Data collection of type ILogicalChannel")>
	Public Property LogicalChannels As ICollection
		Get
			Return CType(GetValue(LogicalChannelsProperty), ICollection)
		End Get
		Set(value As ICollection)
			SetValue(LogicalChannelsProperty, value)
		End Set
	End Property

#End Region


#Region " ChannelStorage attached dependency property "

	Public Shared ReadOnly ChannelStorageProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(ChannelStorage), GetType(ILinkStorageBase),
		GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.Inherits))


	<Category("Common Properties"), Description("Data collection of type IChannelStorage")>
	Public Property ChannelStorage As ILinkStorageBase
		Get
			Return CType(GetValue(ChannelStorageProperty), ILinkStorageBase)
		End Get
		Set(value As ILinkStorageBase)
			SetValue(ChannelStorageProperty, value)
		End Set
	End Property


	Public Shared Sub SetChannelStorage(element As UIElement, value As ILinkStorageBase)
		element.SetValue(ChannelStorageProperty, value)
	End Sub


	Public Shared Function GetChannelStorage(element As UIElement) As ILinkStorageBase
		Return CType(element.GetValue(ChannelStorageProperty), ILinkStorageBase)
	End Function

#End Region


#Region " ShowLinkEditorCommand attached dependency property "

	Public Shared ReadOnly ShowLinkEditorCommandProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(ShowLinkEditorCommand), GetType(ICommand),
		GetType(ShowLinkEditorCommandArgs),
		New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.Inherits))


	<Category("Common Properties"), Description("Loose coupling: command to show link editor")>
	Public Property ShowLinkEditorCommand As ICommand
		Get
			Return CType(GetValue(ShowLinkEditorCommandProperty), ICommand)
		End Get
		Set(value As ICommand)
			SetValue(ShowLinkEditorCommandProperty, value)
		End Set
	End Property


	Public Shared Sub SetShowLinkEditorCommand(element As UIElement, value As ICommand)
		element.SetValue(ShowLinkEditorCommandProperty, value)
	End Sub


	Public Shared Function GetShowLinkEditorCommand(element As UIElement) As ICommand
		Return CType(element.GetValue(ShowLinkEditorCommandProperty), ICommand)
	End Function

#End Region


#Region " LogicalItemSetupTemplate dependency property "

	Public Shared ReadOnly LogicalItemSetupTemplateProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(LogicalItemSetupTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase))


	<Category("Common Properties"), Description("DataTemplate for additional setup for logical channels")>
	Public Property LogicalItemSetupTemplate As DataTemplate
		Get
			Return CType(GetValue(LogicalItemSetupTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(LogicalItemSetupTemplateProperty, value)
		End Set
	End Property

#End Region


#Region " PhysicalHeaderTemplate dependency property "

	Public Shared ReadOnly PhysicalHeaderTemplateProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(PhysicalHeaderTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase))


	<Category("Common Properties"), Description("DataTemplate for table header for physical channels")>
	Public Property PhysicalHeaderTemplate As DataTemplate
		Get
			Return CType(GetValue(PhysicalHeaderTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(PhysicalHeaderTemplateProperty, value)
		End Set
	End Property

#End Region


#Region " PhysicalFooterTemplate dependency property "

	Public Shared ReadOnly PhysicalFooterTemplateProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(PhysicalFooterTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase))


	<Category("Common Properties"), Description("DataTemplate for table footer for physical channels")>
	Public Property PhysicalFooterTemplate As DataTemplate
		Get
			Return CType(GetValue(PhysicalFooterTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(PhysicalFooterTemplateProperty, value)
		End Set
	End Property

#End Region


#Region " PhysicalHeaderButtonsTemplate dependency property "

	Public Shared ReadOnly PhysicalHeaderButtonsTemplateProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(PhysicalHeaderButtonsTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase))


	<Category("Common Properties"), Description("DataTemplate for buttons after the switches over the physical table's header")>
	Public Property PhysicalHeaderButtonsTemplate As DataTemplate
		Get
			Return CType(GetValue(PhysicalHeaderButtonsTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(PhysicalHeaderButtonsTemplateProperty, value)
		End Set
	End Property

#End Region


#Region " LinkCellTemplate attached dependency property "

	Public Shared ReadOnly LinkCellTemplateProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(LinkCellTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.Inherits))


	<Category("Common Properties"), Description("DataTemplate for channel link in link matrix")>
	Public Property LinkCellTemplate As DataTemplate
		Get
			Return CType(GetValue(LinkCellTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(LinkCellTemplateProperty, value)
		End Set
	End Property


	Public Shared Sub SetLinkCellTemplate(element As UIElement, value As DataTemplate)
		element.SetValue(LinkCellTemplateProperty, value)
	End Sub


	Public Shared Function GetLinkCellTemplate(element As UIElement) As DataTemplate
		Return CType(element.GetValue(LinkCellTemplateProperty), DataTemplate)
	End Function

#End Region


#Region " LinkEditorTemplate attached dependency property "

	Public Shared ReadOnly LinkEditorTemplateProperty As DependencyProperty = DependencyProperty.RegisterAttached(
		NameOf(LinkEditorTemplate), GetType(DataTemplate),
		GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(Nothing, FrameworkPropertyMetadataOptions.Inherits))


	<Category("Common Properties"), Description("DataTemplate for channel link in editor window")>
	Public Property LinkEditorTemplate As DataTemplate
		Get
			Return CType(GetValue(LinkEditorTemplateProperty), DataTemplate)
		End Get
		Set(value As DataTemplate)
			SetValue(LinkEditorTemplateProperty, value)
		End Set
	End Property


	Public Shared Sub SetLinkEditorTemplate(element As UIElement, value As DataTemplate)
		element.SetValue(LinkEditorTemplateProperty, value)
	End Sub


	Public Shared Function GetLinkEditorTemplate(element As UIElement) As DataTemplate
		Return CType(element.GetValue(LinkEditorTemplateProperty), DataTemplate)
	End Function

#End Region


#Region " ShowLinks dependency property "

	Public Shared ReadOnly ShowLinksProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(ShowLinks), GetType(Boolean), GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(True, New PropertyChangedCallback(AddressOf OnShownPartsChanged)))


	''' <summary>
	''' A part switched on while the other is shown and both do not fit hides the other; then hide the columns of the
	''' hidden parts.
	''' </summary>
	''' <remarks>
	''' The one place of the rule: the switches are bound two way, so a click, the keyboard and UI Automation's Toggle
	''' all end here.
	''' </remarks>
	Private Shared Sub OnShownPartsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
		Dim this = DirectCast(obj, ChannelEditorControlBase)

		If CBool(args.NewValue) AndAlso this.CanHideDevices Then
			Dim switchedOn = If(args.Property Is ShowLinksProperty, ChannelViewParts.Links, ChannelViewParts.Devices)
			Dim shown = ChannelViewRules.Resolve(this.ShowLinks, this.ShowDevices, If(this.CheckFitsBoth(), True), switchedOn)
			this.ShowParts(shown.ShowLinks, shown.ShowDevices)
		End If

		CustomizableGrid.SetHiddenColumnTags(this, ChannelViewRules.GetHiddenTags(this.ShowLinks, this.ShowDevices))
	End Sub


	<Category("Common Properties"), Description("Whether the link cells and the lines to them are shown")>
	Public Property ShowLinks As Boolean
		Get
			Return CBool(GetValue(ShowLinksProperty))
		End Get
		Set(value As Boolean)
			SetValue(ShowLinksProperty, value)
		End Set
	End Property

#End Region


#Region " ShowDevices dependency property "

	Public Shared ReadOnly ShowDevicesProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(ShowDevices), GetType(Boolean), GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(True, New PropertyChangedCallback(AddressOf OnShownPartsChanged)))


	<Category("Common Properties"), Description("Whether the device columns of the physical rows are shown")>
	Public Property ShowDevices As Boolean
		Get
			Return CBool(GetValue(ShowDevicesProperty))
		End Get
		Set(value As Boolean)
			SetValue(ShowDevicesProperty, value)
		End Set
	End Property

#End Region


#Region " CanHideDevices dependency property "

	Public Shared ReadOnly CanHideDevicesProperty As DependencyProperty = DependencyProperty.Register(
		NameOf(CanHideDevices), GetType(Boolean), GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata(False))


	''' <summary>
	''' Whether the physical rows have device columns: then the switches "Show links" and "Show devices" are shown, and
	''' the devices go when there is no room for both.
	''' </summary>
	<Category("Common Properties"), Description("Whether the physical rows have device columns to hide")>
	Public Property CanHideDevices As Boolean
		Get
			Return CBool(GetValue(CanHideDevicesProperty))
		End Get
		Set(value As Boolean)
			SetValue(CanHideDevicesProperty, value)
		End Set
	End Property

#End Region


#Region " ShowLinksToolTip read-only dependency property "

	Private Shared ReadOnly ShowLinksToolTipPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(ShowLinksToolTip), GetType(String), GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata("Show links"))


	Public Shared ReadOnly ShowLinksToolTipProperty As DependencyProperty = ShowLinksToolTipPropertyKey.DependencyProperty


	<Category("Common Properties"), Description("Tool tip of the switch ""Show links"": what a click does")>
	Public Property ShowLinksToolTip As String
		Get
			Return CStr(GetValue(ShowLinksToolTipProperty))
		End Get
		Private Set(value As String)
			SetValue(ShowLinksToolTipPropertyKey, value)
		End Set
	End Property

#End Region


#Region " ShowDevicesToolTip read-only dependency property "

	Private Shared ReadOnly ShowDevicesToolTipPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
		NameOf(ShowDevicesToolTip), GetType(String), GetType(ChannelEditorControlBase),
		New FrameworkPropertyMetadata("Show devices"))


	Public Shared ReadOnly ShowDevicesToolTipProperty As DependencyProperty = ShowDevicesToolTipPropertyKey.DependencyProperty


	<Category("Common Properties"), Description("Tool tip of the switch ""Show devices"": what a click does")>
	Public Property ShowDevicesToolTip As String
		Get
			Return CStr(GetValue(ShowDevicesToolTipProperty))
		End Get
		Private Set(value As String)
			SetValue(ShowDevicesToolTipPropertyKey, value)
		End Set
	End Property

#End Region


#Region " Commands "

	Public Property AddLogicalCommand As New DelegateCommand(AddressOf AddLogicalCommandExecuted, AddressOf AddLogicalCommandCanExecute)


	Public Property DeleteLogicalCommand As New DelegateCommand(AddressOf DeleteLogicalCommandExecuted, AddressOf DeleteLogicalCommandCanExecute)


	Public Property TestLogicalCommand As New DelegateCommand(AddressOf TestLogicalCommandExecuted)


	Public Property AddPhysicalCommand As New DelegateCommand(AddressOf AddPhysicalCommandExecuted)


	Public Property DeletePhysicalCommand As New DelegateCommand(AddressOf DeletePhysicalCommandExecuted)


	Public Property TestPhysicalCommand As New DelegateCommand(AddressOf TestPhysicalCommandExecuted)

#End Region


#Region " Init and clean-up "

	''' <summary>
	''' Check the room after every layout: the window's width, the scroll bar and the number of channels change it; and
	''' at once, since an editor put back into the tree (a tab selected again) is laid out before it is loaded.
	''' </summary>
	Private Sub LoadedHandler() Handles Me.Loaded
		If Not mIsFollowingLayout Then
			mIsFollowingLayout = True
			AddHandler LayoutUpdated, AddressOf LayoutUpdatedHandler
		End If

		LayoutUpdatedHandler(Me, EventArgs.Empty)
	End Sub


	Private Sub UnloadedHandler() Handles Me.Unloaded
		If Not mIsFollowingLayout Then Return

		mIsFollowingLayout = False
		RemoveHandler LayoutUpdated, AddressOf LayoutUpdatedHandler
	End Sub

#End Region


#Region " Methods to override "

#Region " Logical channels "

	Protected MustOverride Sub AddLogicalCommandOverride()


	Protected MustOverride Sub DeleteLogicalCommandOverride(logChannel As ILogicalChannel)


	Protected MustOverride Sub TestLogicalCommandOverride(logChannel As ILogicalChannel)

#End Region


#Region " Physical channels "

	Protected MustOverride Sub AddPhysicalCommandOverride()


	Protected MustOverride Sub DeletePhysicalCommandOverride(physChannel As IPhysicalChannel)


	Protected MustOverride Sub TestPhysicalCommandOverride(physChannel As IPhysicalChannel)

#End Region

#End Region


#Region " Command checkers "

	Private Function AddLogicalCommandCanExecute(sender As Object) As Boolean
		Return True
	End Function


	Private Function DeleteLogicalCommandCanExecute(sender As Object) As Boolean
		Return AddLogicalCommandCanExecute(sender) AndAlso LogicalChannels.Count > 1
	End Function

#End Region


#Region " Command handlers "

	''' <summary>
	''' Add a new logical channel.
	''' </summary>
	''' <param name="param">Ignored</param>
	Private Sub AddLogicalCommandExecuted(param As Object)
		AddLogicalCommandOverride()
	End Sub


	''' <summary>
	''' Delete the logical channel (command parameter).
	''' </summary>
	''' <param name="param">Channel to delete</param>
	Private Sub DeleteLogicalCommandExecuted(param As Object)
		Dim logChannel = CType(param, ILogicalChannel)
		DeleteLogicalCommandOverride(logChannel)
	End Sub


	''' <summary>
	''' Test a logical channel (command parameter).
	''' </summary>
	''' <param name="param">Channel to test</param>
	Private Sub TestLogicalCommandExecuted(param As Object)
		Dim logChannel = CType(param, ILogicalChannel)
		TestLogicalCommandOverride(logChannel)
	End Sub


	''' <summary>
	''' Add a new physical channel.
	''' </summary>
	''' <param name="param">Ignored</param>
	Private Sub AddPhysicalCommandExecuted(param As Object)
		AddPhysicalCommandOverride()
	End Sub


	''' <summary>
	''' Delete the physical channel (command parameter).
	''' </summary>
	''' <param name="param">Channel to delete</param>
	Private Sub DeletePhysicalCommandExecuted(param As Object)
		Dim physChannel = CType(param, IPhysicalChannel)
		DeletePhysicalCommandOverride(physChannel)
	End Sub


	''' <summary>
	''' Test a physical channel (command parameter).
	''' </summary>
	''' <param name="param">Channel to test</param>
	Private Sub TestPhysicalCommandExecuted(param As Object)
		Dim physChannel = CType(param, IPhysicalChannel)
		TestPhysicalCommandOverride(physChannel)
	End Sub

#End Region


#Region " Event listeners "

	''' <summary>
	''' With both parts shown and no room for both, hide the devices; tell the switches what a click does now.
	''' </summary>
	Private Sub LayoutUpdatedHandler(sender As Object, args As EventArgs)
		If Not CanHideDevices OrElse Not IsVisible Then Return

		Dim fitsBoth = CheckFitsBoth()
		If fitsBoth Is Nothing Then Return

		Dim shown = ChannelViewRules.Resolve(ShowLinks, ShowDevices, fitsBoth.Value, ChannelViewParts.None)
		ShowParts(shown.ShowLinks, shown.ShowDevices)
		ShowLinksToolTip = ChannelViewRules.GetSwitchToolTip(ChannelViewParts.Links, ShowLinks, ShowDevices, fitsBoth.Value)
		ShowDevicesToolTip = ChannelViewRules.GetSwitchToolTip(ChannelViewParts.Devices, ShowLinks, ShowDevices, fitsBoth.Value)
	End Sub

#End Region


#Region " Utility "

	''' <summary>
	''' Set the shown parts, keeping the bindings to the settings.
	''' </summary>
	Private Sub ShowParts(links As Boolean, devices As Boolean)
		If links <> ShowLinks Then
			SetCurrentValue(ShowLinksProperty, links)
		End If

		If devices <> ShowDevices Then
			SetCurrentValue(ShowDevicesProperty, devices)
		End If
	End Sub


	''' <summary>
	''' Whether the physical table has room for the links and the devices together.
	''' </summary>
	''' <returns>Nothing before the table is laid out</returns>
	''' <remarks>
	''' The cells of hidden columns are measured all the same (<see cref="CustomizableGrid.HiddenColumnTags"/>), so the
	''' answer does not depend on what is shown.
	''' </remarks>
	Private Function CheckFitsBoth() As Boolean?
		Dim header = TryCast(GetTemplateChild(PhysicalHeaderPartName), FrameworkElement)
		Dim headerGrid = If(header Is Nothing, Nothing, FindVisualChild(Of CustomizableGrid)(header))
		If headerGrid?.ColumnDefList Is Nothing OrElse headerGrid.ActualWidth <= 0 Then Return Nothing

		Dim available = GetAvailableWidth(headerGrid)
		If Double.IsNaN(available) Then Return Nothing

		Dim cells = GetRowGrids().Prepend(headerGrid).SelectMany(Function(g) g.Children.OfType(Of UIElement)()).ToList()
		Dim columns = headerGrid.ColumnDefList.Select(
			Function(def, idx) (
				Tag:=TryCast(def.Tag, String),
				IsStar:=def.Width.IsStar,
				MinWidth:=def.MinWidth,
				ContentWidth:=cells.Where(Function(c) Grid.GetColumn(c) = idx).Select(Function(c) c.DesiredSize.Width).DefaultIfEmpty(0).Max()))
		Dim widths = ChannelTableWidths.FromColumns(columns)

		Return ChannelViewRules.Fits(widths.GetRequiredWidth(True, True), available)
	End Function


	''' <summary>
	''' The grids of the physical rows.
	''' </summary>
	Private Function GetRowGrids() As IEnumerable(Of CustomizableGrid)
		Dim rows = TryCast(GetTemplateChild(PhysicalRowsPartName), ItemsControl)
		If rows Is Nothing Then Return Enumerable.Empty(Of CustomizableGrid)()

		Return Enumerable.Range(0, rows.Items.Count).
			Select(Function(idx) rows.ItemContainerGenerator.ContainerFromIndex(idx)).
			Where(Function(container) container IsNot Nothing).
			Select(Function(container) FindVisualChild(Of CustomizableGrid)(container)).
			Where(Function(rowGrid) rowGrid IsNot Nothing).
			ToList()
	End Function


	''' <summary>
	''' The width the header grid may take without being cut at the right: up to the viewport of the scroll viewer the
	''' editor is in, or else up to the room the editor was given.
	''' </summary>
	''' <returns>NaN when it cannot be told</returns>
	''' <remarks>
	''' The grid's own width does not tell: a table too wide for its room is laid out wider and cut.
	''' </remarks>
	Private Function GetAvailableWidth(headerGrid As FrameworkElement) As Double
		Dim viewer = FindVisualParent(Of ScrollViewer)(Me)
		Dim outer As FrameworkElement
		Dim outerWidth As Double

		If viewer IsNot Nothing Then
			outer = TryCast(viewer.Template?.FindName("PART_ScrollContentPresenter", viewer), FrameworkElement)
			outerWidth = viewer.ViewportWidth
		Else
			outer = Me
			outerWidth = LayoutInformation.GetLayoutSlot(Me).Width - Margin.Left - Margin.Right
		End If

		If outer Is Nothing OrElse outerWidth <= 0 Then Return Double.NaN

		Dim left = headerGrid.TranslatePoint(New Point(0, 0), outer).X
		Return outerWidth - left - GetRightInset(headerGrid, outer)
	End Function


	''' <summary>
	''' The margins, paddings and borders between the right edge of <paramref name="element"/> and the right edge of
	''' its ancestor <paramref name="outer"/>.
	''' </summary>
	Private Shared Function GetRightInset(element As DependencyObject, outer As DependencyObject) As Double
		Dim inset = 0.0
		Dim node = element

		While node IsNot Nothing AndAlso node IsNot outer
			Dim fe = TryCast(node, FrameworkElement)

			If fe IsNot Nothing Then
				inset += fe.Margin.Right
			End If

			Dim frame = TryCast(node, Border)

			If frame IsNot Nothing Then
				inset += frame.Padding.Right + frame.BorderThickness.Right
			End If

			node = VisualTreeHelper.GetParent(node)
		End While

		Return inset
	End Function

#End Region

End Class

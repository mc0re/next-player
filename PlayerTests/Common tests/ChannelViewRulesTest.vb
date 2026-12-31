Imports System.Reflection
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Data
Imports System.Windows.Interop
Imports System.Windows.Media
Imports System.Windows.Threading
Imports WpfResources


<TestClass>
<TestCategory("Channel tables")>
Public Class ChannelViewRulesTest

    ''' <summary>
    ''' WS_POPUP: a window that is never shown.
    ''' </summary>
    Private Const PopupWindowStyle As Integer = &H80000000


    <TestMethod>
    <DataRow(True, True, Nothing)>
    <DataRow(False, True, "Links")>
    <DataRow(True, False, "Devices")>
    <DataRow(False, False, "Links,Devices")>
    Public Sub GetHiddenTags_Cases_Ok(showLinks As Boolean, showDevices As Boolean, expected As String)
        Assert.AreEqual(expected, ChannelViewRules.GetHiddenTags(showLinks, showDevices))
    End Sub


    <TestMethod>
    <DataRow(400.0, 400.0, True)>
    <DataRow(400.4, 400.0, True)>
    <DataRow(401.0, 400.0, False)>
    Public Sub Fits_Widths_Ok(required As Double, available As Double, expected As Boolean)
        Assert.AreEqual(expected, ChannelViewRules.Fits(required, available))
    End Sub


    <TestMethod>
    <DataRow(ChannelViewParts.Links, True, True, False, True, False)>
    <DataRow(ChannelViewParts.Devices, True, True, False, False, True)>
    <DataRow(ChannelViewParts.Links, True, True, True, True, True)>
    <DataRow(ChannelViewParts.Devices, True, True, True, True, True)>
    <DataRow(ChannelViewParts.Links, True, False, False, True, False)>
    <DataRow(ChannelViewParts.Devices, False, True, False, False, True)>
    Public Sub Resolve_SwitchedOn_OtherGoes(switchedOn As ChannelViewParts, links As Boolean, devices As Boolean,
                                            fitsBoth As Boolean, expectedLinks As Boolean, expectedDevices As Boolean)
        Dim shown = ChannelViewRules.Resolve(links, devices, fitsBoth, switchedOn)

        Assert.AreEqual(expectedLinks, shown.ShowLinks, "links")
        Assert.AreEqual(expectedDevices, shown.ShowDevices, "devices")
    End Sub


    <TestMethod>
    Public Sub ChannelEditor_AutomationToggle_DevicesShownAndSwitchPressed()
        RunOnSta(
            Sub()
                Dim editor As New TestChannelEditor() With {.CanHideDevices = True, .ShowDevices = False}
                Dim button = CreateSwitch(editor, NameOf(ChannelEditorControlBase.ShowDevices))
                Assert.AreEqual("Devices", CustomizableGrid.GetHiddenColumnTags(editor))
                Assert.AreEqual(False, button.IsChecked)

                AutomationToggle(button)

                Assert.IsTrue(editor.ShowDevices, "the editor shows the devices")
                Assert.AreEqual(True, button.IsChecked, "the switch is pressed")
                Assert.IsNull(CustomizableGrid.GetHiddenColumnTags(editor), "no column hidden")

                AutomationToggle(button)

                Assert.IsFalse(editor.ShowDevices)
                Assert.AreEqual(False, button.IsChecked)
                Assert.AreEqual("Devices", CustomizableGrid.GetHiddenColumnTags(editor))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ChannelEditor_PartHiddenByEditor_SwitchFollows()
        RunOnSta(
            Sub()
                Dim editor As New TestChannelEditor() With {.CanHideDevices = True}
                Dim button = CreateSwitch(editor, NameOf(ChannelEditorControlBase.ShowDevices))
                Assert.AreEqual(True, button.IsChecked)

                AutomationToggle(button)
                AutomationToggle(button)
                editor.SetCurrentValue(ChannelEditorControlBase.ShowDevicesProperty, False)

                Assert.AreEqual(False, button.IsChecked, "the binding survives the toggles")
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(True, True, True, True, True)>
    <DataRow(True, True, False, True, False)>
    <DataRow(False, True, False, False, True)>
    <DataRow(True, False, False, True, False)>
    <DataRow(False, False, False, False, False)>
    Public Sub Resolve_RoomChanged_DevicesGo(links As Boolean, devices As Boolean, fitsBoth As Boolean,
                                            expectedLinks As Boolean, expectedDevices As Boolean)
        Dim shown = ChannelViewRules.Resolve(links, devices, fitsBoth, ChannelViewParts.None)

        Assert.AreEqual(expectedLinks, shown.ShowLinks, "links")
        Assert.AreEqual(expectedDevices, shown.ShowDevices, "devices")
    End Sub


    <TestMethod>
    <DataRow(ChannelViewParts.Links, True, False, False, "Show links")>
    <DataRow(ChannelViewParts.Links, False, True, True, "Show links")>
    <DataRow(ChannelViewParts.Links, False, True, False, "Show links instead of devices (widen the window for both)")>
    <DataRow(ChannelViewParts.Links, False, False, False, "Show links")>
    <DataRow(ChannelViewParts.Devices, True, False, False, "Show devices instead of links (widen the window for both)")>
    <DataRow(ChannelViewParts.Devices, True, False, True, "Show devices")>
    <DataRow(ChannelViewParts.Devices, False, True, False, "Show devices")>
    Public Sub GetSwitchToolTip_Cases_Ok(part As ChannelViewParts, links As Boolean, devices As Boolean, fitsBoth As Boolean,
                                         expected As String)
        Assert.AreEqual(expected, ChannelViewRules.GetSwitchToolTip(part, links, devices, fitsBoth))
    End Sub


    <TestMethod>
    Public Sub ChannelTableWidths_Columns_SummedByTag()
        Dim columns = {
            (Tag:="Links", IsStar:=False, MinWidth:=0.0, ContentWidth:=110.0),
            (Tag:=CStr(Nothing), IsStar:=False, MinWidth:=0.0, ContentWidth:=31.0),
            (Tag:=CStr(Nothing), IsStar:=True, MinWidth:=80.0, ContentWidth:=500.0),
            (Tag:="Devices", IsStar:=False, MinWidth:=0.0, ContentWidth:=70.0),
            (Tag:="Devices", IsStar:=True, MinWidth:=60.0, ContentWidth:=0.0),
            (Tag:=CStr(Nothing), IsStar:=False, MinWidth:=40.0, ContentWidth:=27.0)
        }

        Dim widths = ChannelTableWidths.FromColumns(columns)

        Assert.AreEqual(151.0, widths.Common, 0.001)
        Assert.AreEqual(110.0, widths.Links, 0.001)
        Assert.AreEqual(130.0, widths.Devices, 0.001)
        Assert.AreEqual(391.0, widths.GetRequiredWidth(True, True), 0.001)
        Assert.AreEqual(281.0, widths.GetRequiredWidth(False, True), 0.001)
        Assert.AreEqual(151.0, widths.GetRequiredWidth(False, False), 0.001)
    End Sub


    <TestMethod>
    Public Sub ChannelLinkLanes_TwoRows_LineAndMarksEach()
        Dim lines = ChannelLinkLanes.CreateLines({10.0, 30.0}, {20.0, 50.0}, 60, 200)
        Dim marks = ChannelLinkLanes.CreateMarks({10.0, 30.0}, {20.0, 50.0}, 60, 200)

        Assert.AreEqual(2, lines.Figures.Count)
        Assert.AreEqual(New Point(60, 20), lines.Figures(0).StartPoint)
        Assert.AreEqual(4, marks.Children.Count, "a dot and an arrow per row")

        Dim bounds = lines.Bounds
        Assert.AreEqual(10.0, bounds.Left, 0.001)
        Assert.AreEqual(60.0, bounds.Right, 0.001)
        Assert.AreEqual(193.0, bounds.Bottom, 0.001)
        Assert.AreEqual(200.0, marks.Bounds.Bottom, 0.001)
    End Sub


    <TestMethod>
    Public Sub ChannelLinkLanes_RowBelowArrow_Skipped()
        Dim lines = ChannelLinkLanes.CreateLines({10.0}, {198.0}, 60, 200)
        Dim marks = ChannelLinkLanes.CreateMarks({10.0}, {198.0}, 60, 200)

        Assert.AreEqual(0, lines.Figures.Count)
        Assert.AreEqual(0, marks.Children.Count)
    End Sub


    <TestMethod>
    Public Sub ChannelLinkLanes_TakenOutOfTreeAndBack_Drawn()
        RunOnSta(
            Sub()
                Dim rows As New ItemsControl() With {.ItemsSource = {"1", "2"}}
                Dim laneColumns As New ColumnDefinitionList() From {
                    New ColumnDefinition() With {.Width = GridLength.Auto, .Tag = ChannelViewRules.LinksTag}
                }
                Dim headerGrid As New CustomizableGrid() With {.ColumnDefList = laneColumns}
                headerGrid.Children.Add(New Border() With {.Width = 40, .Height = 20})
                Dim header As New Border() With {.Child = headerGrid}
                Dim tables As New StackPanel()
                tables.Children.Add(rows)
                tables.Children.Add(header)
                Dim lanes As New ChannelLinkLanes() With {.LogicalRows = rows, .Target = header}
                Dim page As New Grid()
                page.Children.Add(tables)
                page.Children.Add(lanes)
                Dim host As New ContentControl() With {.Content = page}
                Dim parameters As New HwndSourceParameters("lanes") With {.Width = 200, .Height = 200, .WindowStyle = PopupWindowStyle}

                Using source As New HwndSource(parameters)
                    source.RootVisual = host
                    PumpDispatcher()
                    Assert.IsTrue(HasDrawing(lanes), "drawn when first loaded")

                    host.Content = New TextBlock()
                    PumpDispatcher()
                    host.Content = page
                    PumpDispatcher()

                    Assert.IsTrue(HasDrawing(lanes), "drawn again when put back, as a tab brought back")
                    source.RootVisual = Nothing
                End Using

                Dispatcher.CurrentDispatcher.InvokeShutdown()
            End Sub)
    End Sub


    <TestMethod>
    Public Sub CustomizableGrid_HiddenTag_ColumnEmptyCellMeasured()
        RunOnSta(
            Sub()
                Dim defs As New ColumnDefinitionList() From {
                    New ColumnDefinition() With {.Width = GridLength.Auto},
                    New ColumnDefinition() With {.Width = GridLength.Auto, .Tag = "Devices"},
                    New ColumnDefinition() With {.Width = New GridLength(1, GridUnitType.Star), .MinWidth = 60, .Tag = "Devices"}
                }
                Dim table As New CustomizableGrid() With {.ColumnDefList = defs}
                Dim first As New Border() With {.Width = 30}
                Dim second As New Border() With {.Width = 50}
                Dim third As New Border() With {.Width = 20}
                Grid.SetColumn(second, 1)
                Grid.SetColumn(third, 2)
                table.Children.Add(first)
                table.Children.Add(second)
                table.Children.Add(third)

                CustomizableGrid.SetHiddenColumnTags(table, "Links,Devices")
                table.Measure(New Size(300, 30))
                table.Arrange(New Rect(0, 0, 300, 30))

                Assert.AreEqual(Visibility.Hidden, second.Visibility)
                Assert.AreEqual(Visibility.Visible, first.Visibility)
                Assert.AreEqual(0.0, table.ColumnDefinitions(1).ActualWidth, 0.001)
                Assert.AreEqual(0.0, table.ColumnDefinitions(2).ActualWidth, 0.001)
                Assert.AreEqual(50.0, second.DesiredSize.Width, 0.001, "a hidden cell is still measured")

                CustomizableGrid.SetHiddenColumnTags(table, Nothing)
                table.Measure(New Size(300, 30))
                table.Arrange(New Rect(0, 0, 300, 30))

                Assert.AreEqual(Visibility.Visible, second.Visibility)
                Assert.AreEqual(50.0, table.ColumnDefinitions(1).ActualWidth, 0.001)
                Assert.AreEqual(220.0, table.ColumnDefinitions(2).ActualWidth, 0.001)
            End Sub)
    End Sub


    Private Shared Function CreateSwitch(editor As ChannelEditorControlBase, path As String) As ToggleButton
        Dim button As New ToggleButton()
        BindingOperations.SetBinding(button, ToggleButton.IsCheckedProperty,
            New Binding(path) With {.Source = editor, .Mode = BindingMode.TwoWay})
        Return button
    End Function


    ''' <summary>
    ''' What UI Automation's Toggle does to a toggle button (its automation peer): OnToggle, no click, no command.
    ''' </summary>
    Private Shared Sub AutomationToggle(button As ToggleButton)
        GetType(ToggleButton).GetMethod("OnToggle", BindingFlags.NonPublic Or BindingFlags.Instance).Invoke(button, Nothing)
    End Sub


    ''' <summary>
    ''' Whether the element has drawn anything.
    ''' </summary>
    Private Shared Function HasDrawing(element As Visual) As Boolean
        Dim drawing = VisualTreeHelper.GetDrawing(element)
        Return drawing IsNot Nothing AndAlso drawing.Children.Count > 0
    End Function


    ''' <summary>
    ''' Let the dispatcher run layout, Loaded and rendering.
    ''' </summary>
    Private Shared Sub PumpDispatcher()
        For i = 1 To 3
            Dispatcher.CurrentDispatcher.Invoke(
                Sub()
                End Sub, DispatcherPriority.ApplicationIdle)
        Next
    End Sub


    Private Shared Sub RunOnSta(action As Action)
        Dim failure As Exception = Nothing
        Dim worker As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)

        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        worker.Join()

        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub

End Class

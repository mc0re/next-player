Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Automation
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Markup
Imports NextPlayer
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class AddFlyoutTest

#Region " Tests "

    <TestMethod>
    <DataRow(Key.Down, 3, 0, 0, 2, "", 1, 0)>
    <DataRow(Key.Up, 3, 0, 0, 2, "", 2, 0)>
    <DataRow(Key.Down, 3, 2, 2, 2, "", 0, 2)>
    <DataRow(Key.Home, 3, 2, 1, 2, "", 0, 1)>
    <DataRow(Key.End, 3, 0, 1, 2, "", 2, 1)>
    <DataRow(Key.Right, 3, 0, 0, 2, "", 0, 3)>
    <DataRow(Key.Left, 3, 0, 0, 2, "", 0, 1)>
    <DataRow(Key.Right, 3, 0, 0, 3, "", 0, 0)>
    <DataRow(Key.Left, 3, 0, 0, 0, "", 0, 3)>
    <DataRow(Key.Right, 3, 0, 0, 0, "", 0, 1)>
    <DataRow(Key.Left, 3, 1, 1, 2, "", 1, 1)>
    <DataRow(Key.Right, 3, 1, 1, 2, "", 1, 2)>
    <DataRow(Key.Right, 3, 0, 0, 2, "12", 0, 3)>
    <DataRow(Key.Left, 3, 0, 0, 2, "12", 0, 0)>
    <DataRow(Key.Left, 3, 0, 3, 2, "12", 0, 3)>
    <DataRow(Key.Down, 3, 0, 3, 2, "12", 1, 3)>
    <DataRow(Key.Down, 2, 0, 1, 2, "1", 1, 0)>
    <DataRow(Key.A, 3, 1, 2, 2, "", 1, 2)>
    <DataRow(Key.Down, 0, 0, 0, 2, "", 0, 0)>
    <DataRow(Key.Up, 6, 0, 0, 2, "", 5, 0)>
    <DataRow(Key.Down, 6, 5, 2, 2, "", 0, 2)>
    Public Sub MoveCursor_Key_Ok(key As Key, rowCount As Integer, row As Integer, column As Integer,
                                 defaultColumn As Integer, disabled As String,
                                 expectedRow As Integer, expectedColumn As Integer)
        Dim result = AddFlyoutButton.MoveCursor(
            key, rowCount, row, column, defaultColumn,
            Function(r, c) Not disabled.Contains(c.ToString()))

        Assert.AreEqual(expectedRow, result.Row)
        Assert.AreEqual(expectedColumn, result.Column)
    End Sub


    <TestMethod>
    <DataRow(0.0, 288.0, 282.0, 0.0)>
    <DataRow(72.0, 288.0, 282.0, -66.0)>
    <DataRow(126.0, 288.0, 282.0, -120.0)>
    <DataRow(72.0, 400.0, 282.0, 0.0)>
    <DataRow(100.0, 200.0, 282.0, -100.0)>
    Public Sub GetFlyoutLeft_Sizes_Ok(buttonLeft As Double, boundaryWidth As Double, flyoutWidth As Double,
                                      expected As Double)
        Assert.AreEqual(expected, AddFlyoutButton.GetFlyoutLeft(buttonLeft, boundaryWidth, flyoutWidth), 0.001)
    End Sub


    <TestMethod>
    Public Sub AddPlaceButton_DefaultParameterEqual_IsDefaultPlace()
        RunOnSta(
            Sub()
                Dim btn As New AddPlaceButton() With {
                    .CommandParameter = AddPlaces.After,
                    .DefaultParameter = AddPlaces.After}

                Assert.IsTrue(btn.IsDefaultPlace)
                Assert.AreEqual(AddPlaceButton.DefaultItemStatus, AutomationProperties.GetItemStatus(btn))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddPlaceButton_DefaultParameterChanged_NotDefaultPlace()
        RunOnSta(
            Sub()
                Dim btn As New AddPlaceButton() With {
                    .CommandParameter = AddPlaces.After,
                    .DefaultParameter = AddPlaces.After}

                btn.DefaultParameter = AddPlaces.End

                Assert.IsFalse(btn.IsDefaultPlace)
                Assert.AreEqual("", AutomationProperties.GetItemStatus(btn))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddPlaceButton_CommandParameterChanged_Follows()
        RunOnSta(
            Sub()
                Dim btn As New AddPlaceButton() With {.DefaultParameter = AddPlaces.Before}

                btn.CommandParameter = AddPlaces.After

                Assert.IsFalse(btn.IsDefaultPlace)

                btn.CommandParameter = AddPlaces.Before

                Assert.IsTrue(btn.IsDefaultPlace)
                Assert.AreEqual(AddPlaceButton.DefaultItemStatus, AutomationProperties.GetItemStatus(btn))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddPlaceButton_NoCommandParameter_NotDefaultPlace()
        RunOnSta(
            Sub()
                Dim btn As New AddPlaceButton() With {.DefaultParameter = AddPlaces.After}

                Assert.IsFalse(btn.IsDefaultPlace)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddFlyoutButton_GetRows_Ok()
        RunOnSta(
            Sub()
                Dim row1 As New AddFlyoutRow()
                Dim row2 As New AddFlyoutRow()
                Dim panel As New StackPanel()

                panel.Children.Add(row1)
                panel.Children.Add(New TextBlock())
                panel.Children.Add(row2)

                Dim btn As New AddFlyoutButton() With {.FlyoutContent = panel}
                Dim rows = btn.GetRows()

                Assert.AreEqual(2, rows.Count)
                Assert.AreSame(row1, rows(0))
                Assert.AreSame(row2, rows(1))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddFlyoutButton_GetRowsOneRow_Ok()
        RunOnSta(
            Sub()
                Dim row As New AddFlyoutRow()
                Dim btn As New AddFlyoutButton() With {.FlyoutContent = row}
                Dim rows = btn.GetRows()

                Assert.AreEqual(1, rows.Count)
                Assert.AreSame(row, rows(0))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddFlyoutButton_GetRowsWithSeparators_Ok()
        RunOnSta(
            Sub()
                Dim row1 As New AddFlyoutRow()
                Dim row2 As New AddFlyoutRow()
                Dim row3 As New AddFlyoutRow()
                Dim row4 As New AddFlyoutRow()
                Dim panel As New StackPanel()

                panel.Children.Add(row1)
                panel.Children.Add(New Border())
                panel.Children.Add(row2)
                panel.Children.Add(row3)
                panel.Children.Add(New Border())
                panel.Children.Add(row4)

                Dim btn As New AddFlyoutButton() With {.FlyoutContent = panel}
                Dim rows = btn.GetRows()

                Assert.AreEqual(4, rows.Count)
                Assert.AreSame(row1, rows(0))
                Assert.AreSame(row2, rows(1))
                Assert.AreSame(row3, rows(2))
                Assert.AreSame(row4, rows(3))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddFlyoutButton_GetRowsNoContent_Empty()
        RunOnSta(
            Sub()
                Dim btn As New AddFlyoutButton()

                Assert.AreEqual(0, btn.GetRows().Count)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub AddFlyoutRow_Template_AutomationNamesAndIds()
        RunOnSta(
            Sub()
                Dim row = CreateStyledRow()

                Assert.AreEqual("Volume effect", AutomationProperties.GetName(row.GetPart(0)))
                Assert.AreEqual("AddAutoVolumeItem", AutomationProperties.GetAutomationId(row.GetPart(0)))
                Assert.AreEqual(2, row.GetDefaultColumn())
                Assert.AreEqual("", AutomationProperties.GetItemStatus(row.GetPart(1)))
                Assert.AreEqual("default", AutomationProperties.GetItemStatus(row.GetPart(2)))
                Assert.AreEqual("", AutomationProperties.GetItemStatus(row.GetPart(3)))
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(1, "Before", "Add volume effect before selected action", AddPlaces.Before)>
    <DataRow(2, "After", "Add volume effect after selected action", AddPlaces.After)>
    <DataRow(3, "End", "Add volume effect at end of playlist", AddPlaces.End)>
    Public Sub AddFlyoutRow_TemplatePlace_AutomationNameAndId(column As Integer, suffix As String, text As String,
                                                              place As AddPlaces)
        RunOnSta(
            Sub()
                Dim row = CreateStyledRow()
                Dim part = row.GetPart(column)

                Assert.AreEqual(text, AutomationProperties.GetName(part))
                Assert.AreEqual(text, CStr(part.ToolTip))
                Assert.AreEqual("AddAutoVolumeItem" & suffix, AutomationProperties.GetAutomationId(part))
                Assert.AreEqual(place, part.CommandParameter)
            End Sub)
    End Sub

#End Region


#Region " Utility "

    ' WPF elements need an STA thread and the MSTest threads are MTA.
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


    ' A flyout row with the player's styles, its template applied. Call on an STA thread.
    Private Shared Function CreateStyledRow() As AddFlyoutRow
        Dim row As New AddFlyoutRow() With {
            .ItemId = "AddAutoVolumeItem",
            .Text = "Volume effect",
            .ItemName = "volume effect",
            .DefaultParameter = AddPlaces.After}
        Dim placeDict = LoadSkin("AddPlaceButton.xaml")
        Dim rowDict = LoadSkin("AddFlyoutRow.xaml")

        row.Resources.MergedDictionaries.Add(placeDict)
        row.Resources.MergedDictionaries.Add(rowDict)
        row.Style = CType(rowDict("AddFlyoutRowStyle"), Style)
        row.ApplyTemplate()
        row.Measure(New Size(280, 40))
        row.Arrange(New Rect(0, 0, 280, 40))

        Return row
    End Function


    ' A skin dictionary of the player, parsed from its file; the references that need the application are patched.
    Private Shared Function LoadSkin(fileName As String) As ResourceDictionary
        ' Loads the assembly of the http://nextplayer.nikitins.dk/Common namespace.
        Reflection.Assembly.Load(GetType(Common.StringFormatConverter).Assembly.FullName)

        Dim text = File.ReadAllText(SkinXamlPath(fileName)).Replace("assembly=""", "assembly=NextPlayer""")
        Dim trueValue = "<system:Boolean x:Key=""TrueValue"">True</system:Boolean>"

        text = text.Replace(trueValue, trueValue & "<system:Double x:Key=""DisabledElementOpacity"">0.5</system:Double>")

        Return CType(XamlReader.Parse(text), ResourceDictionary)
    End Function


    ' A dictionary of the player, found from the test's folder up to the solution.
    Private Shared Function SkinXamlPath(fileName As String) As String
        Dim dir As New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)

        While dir IsNot Nothing AndAlso Not File.Exists(Path.Combine(dir.FullName, "NextPlayer.sln"))
            dir = dir.Parent
        End While

        If dir Is Nothing Then Throw New DirectoryNotFoundException("NextPlayer.sln not found above the test folder")

        Return Path.Combine(dir.FullName, "NextPlayer", "Skins", fileName)
    End Function

#End Region

End Class

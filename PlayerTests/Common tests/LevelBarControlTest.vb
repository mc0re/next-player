Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Markup
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class LevelBarControlTest

#Region " Tests "

    <TestMethod>
    Public Sub LevelBarControl_NotClipped_ClipMarksCollapsed()
        RunOnSta(
            Sub()
                Dim ctl = CreateStyledBar()

                Assert.AreEqual(Visibility.Collapsed, PartVisibility(ctl, "ClipFrame"))
                Assert.AreEqual(Visibility.Collapsed, PartVisibility(ctl, "ClipMark"))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub LevelBarControl_Clipped_ClipMarksVisible()
        RunOnSta(
            Sub()
                Dim ctl = CreateStyledBar()

                ctl.IsClipped = True

                Assert.AreEqual(Visibility.Visible, PartVisibility(ctl, "ClipFrame"))
                Assert.AreEqual(Visibility.Visible, PartVisibility(ctl, "ClipMark"))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub LevelBarControl_ClipReset_ClipMarksCollapsed()
        RunOnSta(
            Sub()
                Dim ctl = CreateStyledBar()

                ctl.IsClipped = True
                ctl.IsClipped = False

                Assert.AreEqual(Visibility.Collapsed, PartVisibility(ctl, "ClipFrame"))
                Assert.AreEqual(Visibility.Collapsed, PartVisibility(ctl, "ClipMark"))
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(OutputLevelSource.None, False, False, "No thin bar: this audio device reports no level")>
    <DataRow(OutputLevelSource.None, True, True, "No thin bar: this audio device reports no level")>
    <DataRow(OutputLevelSource.EndpointChannel, False, False,
             "Thin bar: what the audio device reports for it, all programs, before the Windows volume")>
    <DataRow(OutputLevelSource.EndpointChannel, True, True,
             "Thin bar: what the audio device reports for it, all programs, before the Windows volume")>
    <DataRow(OutputLevelSource.EndpointMaster, False, False,
             "Thin bar: what the whole audio device reports, all programs, before the Windows volume")>
    <DataRow(OutputLevelSource.EndpointMaster, True, True,
             "Thin bar: what the whole audio device reports, all programs, before the Windows volume")>
    Public Sub OutputLevelPanel_ToolTip_Ok(source As OutputLevelSource, isClipped As Boolean, clippedLine As Boolean,
                                           lastLine As String)
        RunOnSta(
            Sub()
                Dim dict = LoadLevelBarSkin()
                Dim view As New TestLevelBarView()
                Dim panel As New StackPanel() With {.Style = CType(dict("OutputLevelPanelStyle"), Style)}

                view.LevelReader.IsClipped = isClipped
                view.LevelReader.DeviceSource = source
                panel.DataContext = view
                panel.Dispatcher.Invoke(New Action(Sub() Return), DispatcherPriority.DataBind)

                Dim lines = CStr(panel.ToolTip).Split(ChrW(10))

                Assert.AreEqual(clippedLine, lines(0) = "Clipped: lower the volume of the sounds on this output")
                Assert.AreEqual(lastLine, lines.Last())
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


    ' A level bar with the player's template applied. Call on an STA thread.
    Private Shared Function CreateStyledBar() As LevelBarControl
        Dim dict = LoadLevelBarSkin()
        Dim ctl As New LevelBarControl() With {.Template = CType(dict("LevelBarTemplate"), ControlTemplate)}

        ctl.ApplyTemplate()

        Return ctl
    End Function


    Private Shared Function PartVisibility(ctl As LevelBarControl, partName As String) As Visibility
        Return CType(ctl.Template.FindName(partName, ctl), FrameworkElement).Visibility
    End Function


    ' The level bar dictionary parsed from its file; the style it is based on lives in another dictionary.
    Private Shared Function LoadLevelBarSkin() As ResourceDictionary
        Dim text = File.ReadAllText(SkinXamlPath("LevelBarControl.xaml"))
        Dim template = "<ControlTemplate x:Key=""LevelBarTemplate"""

        text = text.Replace(template, "<Style x:Key=""MainTextStyle"" TargetType=""{x:Type TextBlock}""/>" & template)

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

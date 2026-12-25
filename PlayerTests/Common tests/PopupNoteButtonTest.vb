Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Automation
Imports System.Windows.Controls
Imports System.Windows.Markup
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class PopupNoteButtonTest

#Region " Tests "

    <TestMethod>
    Public Sub PopupNoteButton_Toggle_Opens()
        RunOnSta(
            Sub()
                Dim btn As New PopupNoteButton()

                btn.ToggleNote()

                Assert.IsTrue(btn.IsNoteOpen)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub PopupNoteButton_ToggleTwice_Closed()
        RunOnSta(
            Sub()
                Dim btn As New PopupNoteButton()

                btn.ToggleNote()
                btn.ToggleNote()

                Assert.IsFalse(btn.IsNoteOpen)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub PopupNoteButton_DataContextChanged_Closed()
        RunOnSta(
            Sub()
                Dim btn As New PopupNoteButton() With {.DataContext = "first"}

                btn.ToggleNote()
                btn.DataContext = "second"

                Assert.IsFalse(btn.IsNoteOpen)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub PopupNoteButtonStyle_Note_ToolTipAndHelpText()
        RunOnSta(
            Sub()
                Dim btn = CreateStyledButton()

                btn.Note = "Targets using panning are not affected by this effect"

                Assert.AreEqual(btn.Note, TryCast(btn.ToolTip, String))
                Assert.AreEqual(btn.Note, AutomationProperties.GetHelpText(btn))
                Assert.IsTrue(ToolTipService.GetShowOnDisabled(btn))
                Assert.IsTrue(ToolTipService.GetIsEnabled(btn))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub PopupNoteButtonStyle_Open_ToolTipOff()
        RunOnSta(
            Sub()
                Dim btn = CreateStyledButton()

                btn.ToggleNote()

                Assert.IsFalse(ToolTipService.GetIsEnabled(btn))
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


    ' A button with the player's style, its template applied. Call on an STA thread.
    Private Shared Function CreateStyledButton() As PopupNoteButton
        Dim btn As New PopupNoteButton()
        Dim dict = CType(XamlReader.Parse(File.ReadAllText(SkinXamlPath())), ResourceDictionary)

        btn.Resources.MergedDictionaries.Add(dict)
        btn.Style = CType(dict("PopupNoteButtonStyle"), Style)
        btn.ApplyTemplate()

        Return btn
    End Function


    ' The button's dictionary of the player, found from the test's folder up to the solution.
    Private Shared Function SkinXamlPath() As String
        Dim dir As New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)

        While dir IsNot Nothing AndAlso Not File.Exists(Path.Combine(dir.FullName, "NextPlayer.sln"))
            dir = dir.Parent
        End While

        If dir Is Nothing Then Throw New DirectoryNotFoundException("NextPlayer.sln not found above the test folder")

        Return Path.Combine(dir.FullName, "NextPlayer", "Skins", "PopupNoteButton.xaml")
    End Function

#End Region

End Class

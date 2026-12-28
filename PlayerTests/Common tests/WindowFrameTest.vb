Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Documents
Imports System.Windows.Input
Imports System.Windows.Markup
Imports System.Windows.Shell
Imports NextPlayer
Imports WpfResources


<TestClass>
<TestCategory("WindowFrame")>
Public Class WindowFrameTest

#Region " Tests "

    <TestMethod>
    Public Sub SkinWindowStyle_Normal_CaptionButtons()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(ResizeMode.CanResize, WindowState.Normal)

                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "MinimizeButton").Visibility)
                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "MaximizeButton").Visibility)
                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "CloseButton").Visibility)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Button)(wnd, "RestoreButton").Visibility)

                Dim expectedTips As New Dictionary(Of String, String) From {
                    {"WindowMenuButton", "Window menu"},
                    {"MinimizeButton", "Minimize window"},
                    {"MaximizeButton", "Maximize window"},
                    {"RestoreButton", "Restore window"},
                    {"CloseButton", "Close window"}}

                For Each pair In expectedTips
                    Dim btn = Part(Of Button)(wnd, pair.Key)
                    Assert.AreEqual(pair.Value, TryCast(btn.ToolTip, String), pair.Key & " tool tip")
                    Assert.IsFalse(btn.Focusable, pair.Key & " Focusable")
                    Assert.IsTrue(ToolTipService.GetShowOnDisabled(btn), pair.Key & " ShowOnDisabled")
                Next

                Assert.AreEqual(New Thickness(4, 0, 4, 4), Part(Of AdornerDecorator)(wnd, "ContentArea").Margin)
                Assert.AreEqual(Visibility.Visible, Part(Of Grid)(wnd, "CaptionResizeGrips").Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub SkinWindowStyle_Maximized_RestoreButton()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(ResizeMode.CanResize, WindowState.Maximized)

                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "RestoreButton").Visibility)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Button)(wnd, "MaximizeButton").Visibility)
                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "MinimizeButton").Visibility)
                Assert.AreEqual(New Thickness(0), Part(Of AdornerDecorator)(wnd, "ContentArea").Margin)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Grid)(wnd, "CaptionResizeGrips").Visibility)
                Assert.AreEqual(New Thickness(0), Part(Of Border)(wnd, "WindowBorder").BorderThickness)
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(ResizeMode.NoResize, False)>
    <DataRow(ResizeMode.CanMinimize, True)>
    Public Sub SkinWindowStyle_ResizeMode_Buttons(resizeMode As ResizeMode, minimizeVisible As Boolean)
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(resizeMode, WindowState.Normal)
                Dim expectedMinimize = If(minimizeVisible, Visibility.Visible, Visibility.Collapsed)

                Assert.AreEqual(expectedMinimize, Part(Of Button)(wnd, "MinimizeButton").Visibility)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Button)(wnd, "MaximizeButton").Visibility)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Button)(wnd, "RestoreButton").Visibility)
                Assert.AreEqual(Visibility.Collapsed, Part(Of Grid)(wnd, "CaptionResizeGrips").Visibility)
                Assert.AreEqual(Visibility.Visible, Part(Of Button)(wnd, "CloseButton").Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub WindowFrame_Normal_ChromeOk()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(ResizeMode.CanResize, WindowState.Normal)
                Dim chrome = WindowChrome.GetWindowChrome(wnd)

                Assert.IsNotNull(chrome)
                Assert.AreEqual(New Thickness(0), chrome.GlassFrameThickness)
                Assert.IsFalse(chrome.UseAeroCaptionButtons)
                Assert.AreEqual(New Thickness(WindowFrame.ResizeBorderWidth), chrome.ResizeBorderThickness)
                Assert.AreEqual(WindowFrame.CaptionHeight - WindowFrame.ResizeBorderWidth, chrome.CaptionHeight)

                Dim commands = {SystemCommands.MinimizeWindowCommand, SystemCommands.MaximizeWindowCommand,
                                SystemCommands.RestoreWindowCommand, SystemCommands.CloseWindowCommand,
                                SystemCommands.ShowSystemMenuCommand}

                For Each cmd In commands
                    Assert.IsTrue(wnd.CommandBindings.OfType(Of CommandBinding)().Any(Function(b) b.Command Is cmd), "No binding for " & cmd.Name)
                Next

                Assert.AreEqual(New Thickness(0), WindowFrame.GetMaximizedPadding(wnd))
            End Sub)
    End Sub


    <TestMethod>
    <DataRow(ResizeMode.NoResize, WindowState.Normal)>
    <DataRow(ResizeMode.CanMinimize, WindowState.Normal)>
    <DataRow(ResizeMode.CanResize, WindowState.Maximized)>
    Public Sub WindowFrame_NotResizable_NoResizeBorder(resizeMode As ResizeMode, state As WindowState)
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(resizeMode, state)
                Dim chrome = WindowChrome.GetWindowChrome(wnd)

                Assert.IsNotNull(chrome)
                Assert.AreEqual(New Thickness(0), chrome.ResizeBorderThickness)
                Assert.AreEqual(WindowFrame.CaptionHeight, chrome.CaptionHeight)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub WindowFrame_StyleAppliedTwice_OneSetOfBindings()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow(ResizeMode.CanResize, WindowState.Normal)
                Dim style = wnd.Style

                wnd.Style = Nothing
                wnd.Style = style
                wnd.ApplyTemplate()

                Assert.AreEqual(1, wnd.CommandBindings.OfType(Of CommandBinding)().Count(Function(b) b.Command Is SystemCommands.CloseWindowCommand))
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


    ' A window with the skin's window style; never shown. Call on an STA thread.
    Private Shared Function CreateWindow(resizeMode As ResizeMode, state As WindowState) As Window
        ' Loads the WpfResources assembly for the xmlns of the dictionary.
        Dim frameType = GetType(WindowFrame)
        Assert.IsNotNull(frameType)

        ' The dictionary has a pack://application image; the test host has no entry assembly to resolve it.
        If System.Windows.Application.ResourceAssembly Is Nothing Then
            System.Windows.Application.ResourceAssembly = GetType(NAudioPlayer).Assembly
        End If

        Dim dict = CType(XamlReader.Parse(File.ReadAllText(WindowXamlPath())), ResourceDictionary)
        Dim wnd As New Window() With {.ResizeMode = resizeMode, .WindowState = state}

        wnd.Resources.MergedDictionaries.Add(dict)
        wnd.Style = CType(dict("SkinWindowStyle"), Style)
        wnd.ApplyTemplate()

        Return wnd
    End Function


    Private Shared Function Part(Of T)(wnd As Window, name As String) As T
        Return CType(wnd.Template.FindName(name, wnd), T)
    End Function


    ' The window dictionary of the player, found from the test's folder up to the solution.
    Private Shared Function WindowXamlPath() As String
        Dim dir As New DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory)

        While dir IsNot Nothing AndAlso Not File.Exists(Path.Combine(dir.FullName, "NextPlayer.sln"))
            dir = dir.Parent
        End While

        If dir Is Nothing Then Throw New DirectoryNotFoundException("NextPlayer.sln not found above the test folder")

        Return Path.Combine(dir.FullName, "NextPlayer", "Skins", "Window.xaml")
    End Function

#End Region

End Class

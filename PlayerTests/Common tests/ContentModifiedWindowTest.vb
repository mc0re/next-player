Imports System.IO
Imports System.Reflection
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Markup
Imports System.Windows.Media
Imports System.Windows.Threading
Imports AudioPlayerLibrary
Imports Common
Imports NextPlayer
Imports PlayerActions
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class ContentModifiedWindowTest

#Region " Tests "

    <TestMethod>
    Public Sub DialogButtonStyle_Defaulted_FrameInTextColour()
        RunOnSta(
            Sub()
                Dim textBrush As Brush = Nothing
                Dim frameBrush As Brush = Nothing
                Dim first As Button = Nothing
                Dim second As Button = Nothing
                Dim host = CreateDialogButtons(textBrush, frameBrush, first, second)

                first.IsDefault = True
                UpdateIsDefaulted(host, first, second)

                Assert.IsTrue(first.IsDefaulted)
                Assert.AreSame(textBrush, first.BorderBrush)
                Assert.AreEqual(New Thickness(2), first.BorderThickness)
                Assert.AreEqual(New Thickness(4, 2, 4, 2), first.Padding)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DialogButtonStyle_NotDefault_PlainFrame()
        RunOnSta(
            Sub()
                Dim textBrush As Brush = Nothing
                Dim frameBrush As Brush = Nothing
                Dim first As Button = Nothing
                Dim second As Button = Nothing
                Dim host = CreateDialogButtons(textBrush, frameBrush, first, second)

                first.IsDefault = True
                UpdateIsDefaulted(host, first, second)

                Assert.IsFalse(second.IsDefaulted)
                Assert.AreSame(frameBrush, second.BorderBrush)
                Assert.AreEqual(New Thickness(1), second.BorderThickness)
                Assert.AreEqual(New Thickness(5, 3, 5, 3), second.Padding)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DialogButtonStyle_FocusOnOtherButton_PlainFrame()
        RunOnSta(
            Sub()
                Dim textBrush As Brush = Nothing
                Dim frameBrush As Brush = Nothing
                Dim first As Button = Nothing
                Dim second As Button = Nothing
                CreateDialogButtons(textBrush, frameBrush, first, second)

                first.IsDefault = True
                UpdateIsDefaulted(second, first, second)

                Assert.IsFalse(first.IsDefaulted)
                Assert.AreEqual(New Thickness(1), first.BorderThickness)
                Assert.AreSame(frameBrush, first.BorderBrush)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DialogButtonStyle_Defaulted_ContentBoxUnchanged()
        RunOnSta(
            Sub()
                Dim textBrush As Brush = Nothing
                Dim frameBrush As Brush = Nothing
                Dim first As Button = Nothing
                Dim second As Button = Nothing
                Dim host = CreateDialogButtons(textBrush, frameBrush, first, second)

                first.IsDefault = True
                UpdateIsDefaulted(host, first, second)

                Assert.AreEqual(second.BorderThickness.Left + second.Padding.Left, first.BorderThickness.Left + first.Padding.Left)
                Assert.AreEqual(second.BorderThickness.Top + second.Padding.Top, first.BorderThickness.Top + first.Padding.Top)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ContentModifiedWindow_Frame_NoResize()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow()

                Assert.AreEqual(ResizeMode.NoResize, wnd.ResizeMode)
                Assert.AreEqual(SizeToContent.Height, wnd.SizeToContent)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ContentModifiedWindow_Defaults_SaveIsDefault()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow()
                Dim saveButton = CType(wnd.FindName("SaveButton"), Button)
                Dim discardButton = CType(wnd.FindName("DiscardButton"), Button)
                Dim cancelButton = CType(wnd.FindName("CancelButton"), Button)

                Assert.IsTrue(saveButton.IsDefault)
                Assert.IsFalse(cancelButton.IsDefault)
                Assert.IsTrue(cancelButton.IsCancel)
                Assert.AreEqual(Visibility.Visible, discardButton.Visibility)

                Assert.AreEqual("Save the playlist first", TryCast(saveButton.ToolTip, String))
                Assert.AreEqual("Go on without saving", TryCast(discardButton.ToolTip, String))
                Assert.AreEqual("Go back without saving", TryCast(cancelButton.ToolTip, String))

                Assert.AreEqual("Save...", saveButton.Content)
                Assert.AreEqual("Don't save", discardButton.Content)
                Assert.AreEqual("Cancel", cancelButton.Content)

                Assert.IsTrue(ToolTipService.GetShowOnDisabled(saveButton))
                Assert.IsTrue(ToolTipService.GetShowOnDisabled(discardButton))
                Assert.IsTrue(ToolTipService.GetShowOnDisabled(cancelButton))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ContentModifiedWindow_YesNoForm_CancelIsDefault()
        RunOnSta(
            Sub()
                Dim wnd = CreateWindow()

                wnd.IsDiscardShown = False
                wnd.IsSaveDefault = False
                wnd.SaveCaption = "Remove"
                wnd.Dispatcher.Invoke(Sub() Return, DispatcherPriority.DataBind)

                Dim saveButton = CType(wnd.FindName("SaveButton"), Button)
                Dim discardButton = CType(wnd.FindName("DiscardButton"), Button)
                Dim cancelButton = CType(wnd.FindName("CancelButton"), Button)

                Assert.IsFalse(saveButton.IsDefault)
                Assert.IsTrue(cancelButton.IsDefault)
                Assert.IsTrue(cancelButton.IsCancel)
                Assert.AreEqual(Visibility.Collapsed, discardButton.Visibility)
                Assert.AreEqual("Remove", saveButton.Content)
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


    ' A host with two buttons of DialogButtonStyle, laid out. Call on an STA thread.
    Private Shared Function CreateDialogButtons(ByRef textBrush As Brush, ByRef frameBrush As Brush,
                                                ByRef first As Button, ByRef second As Button) As Border
        ' The XAML namespaces of the dictionary map to the assemblies of these types: load them before parsing
        Dim mapped = {GetType(PlayerActionFile).Assembly, GetType(DelayTypes).Assembly, GetType(StringFormatConverter).Assembly,
                      GetType(ParallelPlayButton).Assembly}
        Assert.IsNotNull(mapped)

        Dim text = File.ReadAllText(SkinXamlPath("Buttons.xaml"))
        Dim anchor = "<res:EnumToVisibilityConverter x:Key=""EnumToVisibleCollapsedConverter""/>"
        Dim doubles = "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""MouseOverOpacity"">0.6</system:Double>" &
                      "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""DisabledTextOpacity"">0.4</system:Double>" &
                      "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""DisabledElementOpacity"">0.5</system:Double>"

        Dim dict = CType(XamlReader.Parse(text.Replace(anchor, anchor & doubles)), ResourceDictionary)
        Dim style = CType(dict("DialogButtonStyle"), Style)

        textBrush = New SolidColorBrush(Colors.Orange)
        frameBrush = New SolidColorBrush(Colors.Black)
        first = New Button() With {.Style = style, .Content = "First"}
        second = New Button() With {.Style = style, .Content = "Second"}

        Dim panel As New StackPanel() With {.Orientation = Orientation.Horizontal}

        panel.Children.Add(first)
        panel.Children.Add(second)

        Dim host As New Border() With {.Child = panel}

        host.Resources.MergedDictionaries.Add(dict)
        host.Resources.Add("RectButtonTextBrush", textBrush)
        host.Resources.Add("RectButtonFrameBrush", frameBrush)
        host.Measure(New Size(300, 40))
        host.Arrange(New Rect(0, 0, 300, 40))
        host.UpdateLayout()

        Return host
    End Function


    ' WPF sets Button.IsDefaulted from the keyboard focus through the private Button.UpdateIsDefaulted; a test has no active window, so call it by reflection.
    Private Shared Sub UpdateIsDefaulted(focus As IInputElement, ParamArray buttons() As Button)
        Dim method = GetType(Button).GetMethod("UpdateIsDefaulted", BindingFlags.NonPublic Or BindingFlags.Instance)

        For Each btn In buttons
            method.Invoke(btn, {focus})
        Next

        For Each btn In buttons
            btn.UpdateLayout()
        Next
    End Sub


    ' The dialog, never shown, its bindings run. Call on an STA thread.
    Private Shared Function CreateWindow() As ContentModifiedWindow
        ' The dictionaries have pack://application images; the test host has no entry assembly to resolve them.
        If System.Windows.Application.ResourceAssembly Is Nothing Then
            System.Windows.Application.ResourceAssembly = GetType(NAudioPlayer).Assembly
        End If

        Dim wnd As New ContentModifiedWindow(Nothing)

        wnd.Dispatcher.Invoke(Sub() Return, DispatcherPriority.DataBind)

        Return wnd
    End Function


    ' A skin dictionary of the player, found from the test's folder up to the solution.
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

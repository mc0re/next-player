Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Markup
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class ParallelPlayButtonTest

#Region " Tests "

    <TestMethod>
    Public Sub ParallelPlayButton_Armed_RoundTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim button = CreateButton(CreateFileAction(), "ParallelPlayFileButtonStyle", dict)

                Assert.AreSame(dict("RoundButtonTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_Playing_PlayingTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                button.UpdateLayout()

                Assert.AreSame(dict("ParallelPlayingFileTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_Paused_PausedTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                act.Stop(True)
                button.UpdateLayout()

                Assert.AreSame(dict("ParallelPausedFileTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_PausedThenResumed_PlayingTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                act.Stop(True)
                act.Start()
                button.UpdateLayout()

                Assert.AreSame(dict("ParallelPlayingFileTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_PausedEffect_PausedEffectTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateEffectAction()
                Dim button = CreateButton(act, "ParallelPlayEffectButtonStyle", dict)

                StartOnTarget(act)
                act.Stop(True)
                button.UpdateLayout()

                Assert.AreSame(dict("ParallelPausedEffectTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_PlayingEffect_PlayingEffectTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateEffectAction()
                Dim button = CreateButton(act, "ParallelPlayEffectButtonStyle", dict)

                StartOnTarget(act)
                button.UpdateLayout()

                Assert.AreSame(dict("ParallelPlayingEffectTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_PausedInactive_InactiveTemplate()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                act.IsActiveParallel = False
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                act.Stop(True)
                button.UpdateLayout()

                Assert.AreSame(dict("RoundButtonInactiveTemplate"), button.Template)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_Paused_ToolTipPaused()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                act.Stop(True)
                button.UpdateLayout()

                Assert.AreEqual("Paused: press to restart; Resume continues", TryCast(button.ToolTip, String))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ParallelPlayButton_Playing_ToolTipStartStop()
        RunOnSta(
            Sub()
                Dim dict As ResourceDictionary = Nothing
                Dim act = CreateFileAction()
                Dim button = CreateButton(act, "ParallelPlayFileButtonStyle", dict)

                act.Start()
                button.UpdateLayout()

                Assert.AreEqual("Press to start / stop", TryCast(button.ToolTip, String))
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


    Private Shared Function CreateFileAction() As PlayerAction
        Return New PlayerActionComment() With {
            .ExecutionType = ExecutionTypes.Parallel, .HasParallelIndex = True, .ParallelIndex = 3, .IsActiveParallel = True}
    End Function


    Private Shared Function CreateEffectAction() As PlayerActionEffect
        Return New PlayerActionEffect() With {
            .ExecutionType = ExecutionTypes.Parallel, .HasParallelIndex = True, .ParallelIndex = 3, .IsActiveParallel = True}
    End Function


    ' An effect plays only while a target plays: start a file as its target first.
    Private Shared Sub StartOnTarget(effect As PlayerActionEffect)
        Dim target As New PlayerActionFile() With {.ExecutionType = ExecutionTypes.Parallel}

        target.Start()
        effect.TargetList.Add(target)
        effect.Start()
    End Sub


    ' A button with the given style of the player, its template applied and laid out. Call on an STA thread.
    Private Shared Function CreateButton(action As PlayerAction, styleKey As String, ByRef dict As ResourceDictionary) As ParallelPlayButton
        ' The XAML namespaces of the dictionary map to the assemblies of these types: load them before parsing
        Dim mapped = {GetType(PlayerActionFile).Assembly, GetType(DelayTypes).Assembly, GetType(StringFormatConverter).Assembly,
                      GetType(ParallelPlayButton).Assembly}

        Dim text = File.ReadAllText(SkinXamlPath("Buttons.xaml"))
        Dim anchor = "<res:EnumToVisibilityConverter x:Key=""EnumToVisibleCollapsedConverter""/>"
        Dim doubles = "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""MouseOverOpacity"">0.6</system:Double>" &
                      "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""DisabledTextOpacity"">0.4</system:Double>" &
                      "<system:Double xmlns:system=""clr-namespace:System;assembly=mscorlib"" x:Key=""DisabledElementOpacity"">0.5</system:Double>"

        dict = CType(XamlReader.Parse(text.Replace(anchor, anchor & doubles)), ResourceDictionary)

        Dim button As New ParallelPlayButton()

        button.Resources.MergedDictionaries.Add(dict)
        button.DataContext = action
        button.Style = CType(dict(styleKey), Style)
        button.ApplyTemplate()
        button.Measure(New Size(36, 36))
        button.Arrange(New Rect(0, 0, 36, 36))
        button.UpdateLayout()

        Return button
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

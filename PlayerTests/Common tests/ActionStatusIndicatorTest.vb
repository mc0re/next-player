Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Markup
Imports System.Windows.Media
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class ActionStatusIndicatorTest

#Region " Tests "

    <TestMethod>
    Public Sub ActionStatusIndicator_Playing_PlayingMarkOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment()
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Visible, playing.Visibility)
                Assert.AreEqual(Visibility.Collapsed, paused.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_Paused_PausedMarkOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment()
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                act.Stop(True)
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Collapsed, playing.Visibility)
                Assert.AreEqual(Visibility.Visible, paused.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_PausedThenResumed_PlayingMarkOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment()
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                act.Stop(True)
                act.Start()
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Visible, playing.Visibility)
                Assert.AreEqual(Visibility.Collapsed, paused.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_Stopped_NoMark()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment()
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                act.Stop(False)
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Collapsed, playing.Visibility)
                Assert.AreEqual(Visibility.Collapsed, paused.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_Paused_ToolTipPaused()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment()
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                act.Stop(True)
                indicator.UpdateLayout()

                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(paused)
                Assert.AreEqual("Paused at 00:00", TryCast(paused.ToolTip, String))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_PlayingParallel_PlayingMarkOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment() With {.ExecutionType = ExecutionTypes.Parallel}
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Visible, playing.Visibility)
                Assert.AreEqual(Visibility.Collapsed, paused.Visibility)
                Assert.AreEqual(Visibility.Visible, CType(VisualTreeHelper.GetParent(playing), UIElement).Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub ActionStatusIndicator_PausedParallel_PausedMarkOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionComment() With {.ExecutionType = ExecutionTypes.Parallel}
                Dim indicator = CreateIndicator(act, graphics)

                act.Start()
                act.Stop(True)
                indicator.UpdateLayout()

                Dim playing = FindImage(indicator, graphics("PlayingImage"))
                Dim paused = FindImage(indicator, graphics("PausedImage"))
                Assert.IsNotNull(playing)
                Assert.IsNotNull(paused)
                Assert.AreEqual(Visibility.Collapsed, playing.Visibility)
                Assert.AreEqual(Visibility.Visible, paused.Visibility)
                Assert.AreEqual(Visibility.Visible, CType(VisualTreeHelper.GetParent(paused), UIElement).Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DelayReferenceIcon_TriggeredParallelEffect_ActionIconOnly()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionEffect() With {
                    .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.TimedFromStart, .DelayReference = DelayReferences.LastAction}
                Dim presenter = CreateDelayReferenceIcon(act, graphics)
                Dim root = CType(VisualTreeHelper.GetChild(presenter, 0), FrameworkElement)

                Dim action = FindImage(root, graphics("DelayReferenceActionImage"))
                Dim producer = FindImage(root, graphics("DelayReferenceProducerImage"))
                Dim wallClock = FindImage(root, graphics("DelayReferenceWallClockImage"))
                Dim playClock = FindImage(root, graphics("DelayReferencePlayClockImage"))
                Assert.IsNotNull(action)
                Assert.IsNotNull(producer)
                Assert.IsNotNull(wallClock)
                Assert.IsNotNull(playClock)
                Assert.AreEqual(Visibility.Visible, root.Visibility)
                Assert.AreEqual(Visibility.Visible, action.Visibility)
                Assert.AreEqual(Visibility.Collapsed, producer.Visibility)
                Assert.AreEqual(Visibility.Collapsed, wallClock.Visibility)
                Assert.AreEqual(Visibility.Collapsed, playClock.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DelayReferenceIcon_TriggeredParallelPanning_WallClockIconShown()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionPanningAutomation() With {
                    .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.TimedFromStart, .DelayReference = DelayReferences.WallClock}
                Dim presenter = CreateDelayReferenceIcon(act, graphics)
                Dim root = CType(VisualTreeHelper.GetChild(presenter, 0), FrameworkElement)

                Dim wallClock = FindImage(root, graphics("DelayReferenceWallClockImage"))
                Assert.IsNotNull(wallClock)
                Assert.AreEqual(Visibility.Visible, root.Visibility)
                Assert.AreEqual(Visibility.Visible, wallClock.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DelayReferenceIcon_MainEffect_Collapsed()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionEffect() With {
                    .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart}
                Dim presenter = CreateDelayReferenceIcon(act, graphics)
                Dim root = CType(VisualTreeHelper.GetChild(presenter, 0), FrameworkElement)

                Assert.AreEqual(Visibility.Collapsed, root.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DelayReferenceIcon_ManualParallelEffect_Collapsed()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionEffect() With {
                    .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.Manual}
                Dim presenter = CreateDelayReferenceIcon(act, graphics)
                Dim root = CType(VisualTreeHelper.GetChild(presenter, 0), FrameworkElement)

                Assert.AreEqual(Visibility.Collapsed, root.Visibility)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub DelayReferenceIcon_TriggeredParallelFile_ProducerIconShown()
        RunOnSta(
            Sub()
                Dim graphics As ResourceDictionary = Nothing
                Dim act As New PlayerActionFile() With {
                    .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.TimedAfterEnd, .DelayReference = DelayReferences.LastProducer}
                Dim presenter = CreateDelayReferenceIcon(act, graphics)
                Dim root = CType(VisualTreeHelper.GetChild(presenter, 0), FrameworkElement)

                Dim producer = FindImage(root, graphics("DelayReferenceProducerImage"))
                Assert.IsNotNull(producer)
                Assert.AreEqual(Visibility.Visible, root.Visibility)
                Assert.AreEqual(Visibility.Visible, producer.Visibility)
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


    ' An indicator with the player's style and images, its template applied and laid out. Call on an STA thread.
    Private Shared Function CreateIndicator(action As PlayerAction, ByRef graphics As ResourceDictionary) As ActionStatusIndicator
        ' The XAML namespaces of the dictionaries map to the assemblies of these types: load them before parsing
        Dim mapped = {GetType(PlayerActionFile).Assembly, GetType(DelayTypes).Assembly, GetType(StringFormatConverter).Assembly}

        Dim indicator As New ActionStatusIndicator()
        Dim statusDict = CType(XamlReader.Parse(File.ReadAllText(SkinXamlPath("ActionStatusIndicator.xaml"))), ResourceDictionary)

        graphics = CType(XamlReader.Parse(File.ReadAllText(SkinXamlPath("Graphics.xaml"))), ResourceDictionary)
        indicator.Resources.MergedDictionaries.Add(graphics)
        indicator.Resources.MergedDictionaries.Add(statusDict)
        indicator.DataContext = action
        indicator.Style = CType(statusDict("ActionStatusIndicatorStyle"), Style)
        indicator.ApplyTemplate()
        indicator.Measure(New Size(36, 36))
        indicator.Arrange(New Rect(0, 0, 36, 36))
        indicator.UpdateLayout()

        Return indicator
    End Function


    ' The delay reference icon of a playlist row with the player's template and images, laid out. Call on an STA thread.
    Private Shared Function CreateDelayReferenceIcon(action As PlayerAction, ByRef graphics As ResourceDictionary) As ContentPresenter
        Dim mapped = {GetType(PlayerActionFile).Assembly, GetType(DelayTypes).Assembly, GetType(StringFormatConverter).Assembly}

        Dim presenter As New ContentPresenter()
        Dim statusDict = CType(XamlReader.Parse(File.ReadAllText(SkinXamlPath("ActionStatusIndicator.xaml"))), ResourceDictionary)

        graphics = CType(XamlReader.Parse(File.ReadAllText(SkinXamlPath("Graphics.xaml"))), ResourceDictionary)
        presenter.Resources.MergedDictionaries.Add(graphics)
        presenter.Resources.MergedDictionaries.Add(statusDict)
        presenter.ContentTemplate = CType(statusDict("DelayReferenceIconTemplate"), DataTemplate)
        presenter.Content = action
        presenter.ApplyTemplate()
        presenter.Measure(New Size(42, 42))
        presenter.Arrange(New Rect(0, 0, 42, 42))
        presenter.UpdateLayout()

        Return presenter
    End Function


    ' The first image below the root that shows the given source, or Nothing.
    Private Shared Function FindImage(root As DependencyObject, source As Object) As Image
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))

        For i = 0 To VisualTreeHelper.GetChildrenCount(root) - 1
            Dim child = VisualTreeHelper.GetChild(root, i)
            Dim img = TryCast(child, Image)

            If img IsNot Nothing AndAlso ReferenceEquals(img.Source, source) Then Return img

            Dim found = FindImage(child, source)

            If found IsNot Nothing Then Return found
        Next

        Return Nothing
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

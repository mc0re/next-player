Imports System.IO
Imports System.Threading
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports NextPlayer
Imports PlayerActions
Imports Serilog


''' <summary>
''' Real files (<see cref="PlayerActionFile"/>) with a real <see cref="NAudioPlayer"/> on test outputs, played by the
''' real <see cref="AudioPlaybackLibrary"/> through <see cref="TestPlaybackDriver"/>, in the shape of
''' "All features example.tpl": "Love" with its panning effect row, then the cross-fade "Creature" with its volume
''' effect row and a cue.
''' </summary>
''' <remarks>
''' The player opens, seeks and plays on its own thread, as in the application; the test devices read nothing (the
''' test reads their mixers), so a file stays where it was put. The stream is 3 s of stereo.
''' </remarks>
<TestClass>
<TestCategory("File playback")>
Public Class FilePlaybackTest

#Region " Fields "

    Private mList As PlayerActionCollection


    Private mDriver As TestPlaybackDriver


    Private mPlayer As NAudioPlayer


    Private mHosts As OutputDeviceHosts


    Private mLeft As TestFailingOutputInterface


    Private mRight As TestFailingOutputInterface


    Private mStorage As TestAudioEnvironmentStorage


    Private mTempFile As String

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether the volume effect row of "Love" is enabled (the user disabled it in the example).
    ''' </summary>
    Private Property IsFadeEnabled As Boolean

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
    End Sub


    <ClassCleanup>
    Public Shared Sub CleanupClass()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub


    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        ' A change blends in over one read of 20 ms, an effect's update glides over two (its step 20 ms), as the level
        ' helpers read
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(
            New TestConfig With {.VolumeBlendMilliseconds = 20, .EffectStepMilliseconds = 20})
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)

        ' The example's set-up on the user's computer: the two channels of one stereo device, left and right, the
        ' stereo sides kept apart by the links
        mStorage = New TestAudioEnvironmentStorage("1:0:++|-1,+|-1;1:0:++|1,+|1")
        mLeft = New TestFailingOutputInterface With {.Channels = 2}
        mRight = New TestFailingOutputInterface With {.Channels = 2}
        mStorage.Physical(0).AudioInterface = mLeft
        mStorage.Physical(0).DeviceChannel = 1
        mStorage.Physical(0).X = -1
        mStorage.Physical(1).AudioInterface = mRight
        mStorage.Physical(1).DeviceChannel = 2
        mStorage.Physical(1).X = 1
        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(mStorage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(2, "0.5,0.25 x 132300"))

        mHosts = New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(mHosts)
        mPlayer = New NAudioPlayer()
        InterfaceMapper.SetInstance(Of IAudioPlayer)(mPlayer)
        mTempFile = Path.GetTempFileName()
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        mPlayer.Dispose()
        mHosts.CloseAll()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        File.Delete(mTempFile)
    End Sub

#End Region


#Region " Manual start "

    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub PlaySelected_TickWhileStarting_PlaysFromMark(isTickFirst As Boolean)
        CreateExample(isTickFirst)
        Item(Of PlayerActionFile)("Creature").PlayFromPosition = TimeSpan.FromMilliseconds(2000)

        Play("Creature", ManualStarts.PlaySelected)
        Dim position = PlayedPosition("Creature")

        Assert.AreEqual(2000, position, 1, $"Played from {position} ms")
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub PlaySelected_TickWhileStarting_PlaysFromStartPosition(isTickFirst As Boolean)
        CreateExample(isTickFirst)

        Play("Creature", ManualStarts.PlaySelected)
        Dim position = PlayedPosition("Creature")

        Assert.AreEqual(1000, position, 1, $"Played from {position} ms")
    End Sub


    <TestMethod>
    Public Sub PlaySelected_TickWhileStarting_EffectRowInStep()
        CreateExample(False)
        Item(Of PlayerActionFile)("Creature").PlayFromPosition = TimeSpan.FromMilliseconds(2000)

        Play("Creature", ManualStarts.PlaySelected)
        PlayedPosition("Creature")
        mDriver.Tick(100)

        Dim position = Item(Of PlayerAction)("Bounce").PlayPosition.TotalMilliseconds

        Assert.AreEqual(1000, position, 1, $"Effect at {position} ms")
    End Sub

#End Region


#Region " Panning effect "

    <TestMethod>
    <DataRow(False, False)>
    <DataRow(True, False)>
    <DataRow(False, True)>
    <DataRow(True, True)>
    Public Sub PanEffect_Runs_OutputGainsMove(isTickFirst As Boolean, isFadeEnabled As Boolean)
        Me.IsFadeEnabled = isFadeEnabled
        CreateExample(isTickFirst)
        Play("Love", ManualStarts.PlayNext)
        PlayedPosition("Love")

        MoveTo("Love", 500)
        Dim leftAt500 = LastSampleLevel(mLeft, 1)
        Dim rightAt500 = LastSampleLevel(mRight, 2)
        MoveTo("Love", 1500)
        Dim leftAt1500 = LastSampleLevel(mLeft, 1)
        Dim rightAt1500 = LastSampleLevel(mRight, 2)

        Assert.IsTrue(leftAt500 > 5 * rightAt500, $"At -1: left {leftAt500}, right {rightAt500}")
        Assert.IsTrue(rightAt1500 > 5 * leftAt1500, $"At 1: left {leftAt1500}, right {rightAt1500}")
    End Sub

#End Region


#Region " Output level "

    <TestMethod>
    Public Sub OutputLevel_BeforeStart_Zero()
        CreateExample(False)

        Dim levels = ReadLevels()

        Assert.AreEqual(0F, levels(0).Peak)
        Assert.AreEqual(0F, levels(1).Peak)
    End Sub


    <TestMethod>
    <DataRow(False)>
    <DataRow(True)>
    Public Sub OutputLevel_PanEffect_LeftThenRight(isTickFirst As Boolean)
        CreateExample(isTickFirst)
        Play("Love", ManualStarts.PlayNext)
        PlayedPosition("Love")

        MoveTo("Love", 500)
        Dim atLeft = MeasureLevels()
        MoveTo("Love", 1500)
        Dim atRight = MeasureLevels()

        Assert.IsTrue(atLeft(0).Peak > 5 * atLeft(1).Peak, $"At -1: left {atLeft(0)}, right {atLeft(1)}")
        Assert.IsTrue(atRight(1).Peak > 5 * atRight(0).Peak, $"At 1: left {atRight(0)}, right {atRight(1)}")
        Assert.IsTrue(atLeft(0).Rms > 0, $"At -1: left {atLeft(0)}")
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' "Love" (balance 0.7) with its rows as in the example: disabled comments, "Fade" (<see cref="IsFadeEnabled"/>),
    ''' "Pan" (Assign: centre, left at 0.5 s, right at 1.5 s, centre at 2.5 s), the parallel "Chime"; then the
    ''' cross-fade "Creature" (start position 1 s, 2.9 s after the start of "Love") with "Bounce" and the cue "Slide".
    ''' </summary>
    ''' <remarks>The cue lets a tick run while it starts, as a slide or a text window holds the UI thread.</remarks>
    Private Sub CreateExample(isTickFirst As Boolean)
        mList = New PlayerActionCollection()
        ' The collection maps itself as the logical channels; it has none
        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(New TestAudioChannelStorage())

        mList.Items.Add(CreateFile("Love", ExecutionTypes.MainStopPrev))
        Item(Of PlayerActionFile)("Love").Balance = 0.7
        mList.Items.Add(New PlayerActionComment With {.Name = "Effect starts...", .IsEnabled = False})

        Dim fade As New PlayerActionEffect With {
            .Name = "Fade", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .OperationType = EffectOperationTypes.ChainMultiply,
            .HasDuration = False, .EffectTargetMain = EffectTargets.All, .EffectTargetParallel = EffectTargets.All,
            .IsEnabled = IsFadeEnabled
        }
        fade.AutomationPointList.Add(New AutomationPoint(0, 0))
        fade.AutomationPointList.Add(New AutomationPoint(400, 0.97F))
        mList.Items.Add(fade)
        mList.Items.Add(New PlayerActionComment With {.Name = "Panning effect...", .IsEnabled = False})

        Dim pan As New PlayerActionPanningAutomation With {
            .Name = "Pan", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .OperationType = EffectOperationTypes.Assign,
            .HasDuration = False, .EffectTargetMain = EffectTargets.All, .EffectTargetParallel = EffectTargets.All
        }
        pan.AutomationPointList.Add(New AutomationPoint(0, 0))
        pan.AutomationPointList.Add(New AutomationPoint(500, -1))
        pan.AutomationPointList.Add(New AutomationPoint(1500, 1))
        pan.AutomationPointList.Add(New AutomationPoint(2500, 0))
        mList.Items.Add(pan)
        mList.Items.Add(New PlayerActionComment With {.Name = "Ordinary parallel..."})
        mList.Items.Add(CreateFile("Chime", ExecutionTypes.Parallel))
        mList.Items.Add(New PlayerActionComment With {.Name = "Sound starts...", .IsEnabled = False})

        Dim creature = CreateFile("Creature", ExecutionTypes.MainCrossFade)
        creature.DelayType = DelayTypes.TimedFromStart
        creature.DelayReference = DelayReferences.LastProducer
        creature.DelayBefore = TimeSpan.FromMilliseconds(2900)
        creature.StartPosition = TimeSpan.FromMilliseconds(1000)
        mList.Items.Add(creature)

        Dim bounce As New PlayerActionEffect With {
            .Name = "Bounce", .ExecutionType = ExecutionTypes.MainContinuePrev, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .OperationType = EffectOperationTypes.ChainMultiply,
            .HasDuration = True, .Duration = TimeSpan.FromMilliseconds(2000),
            .EffectTargetMain = EffectTargets.All, .EffectTargetParallel = EffectTargets.All
        }
        bounce.AutomationPointList.Add(New AutomationPoint(0, 1))
        bounce.AutomationPointList.Add(New AutomationPoint(2000, 0.5F))
        mList.Items.Add(bounce)

        mList.Items.Add(New TestPlayerCue With {
            .Name = "Slide", .ExecutionType = ExecutionTypes.Parallel, .DelayType = DelayTypes.TimedFromStart,
            .DelayReference = DelayReferences.LastProducer, .StartHook = Sub() mDriver.Tick(100)
        })

        mList.ArrangeStructure()
        mDriver = New TestPlaybackDriver(mList) With {.IsTickFirst = isTickFirst}
    End Sub


    Private Function CreateFile(name As String, executionType As ExecutionTypes) As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = name,
            .ExecutionType = executionType,
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(3),
            .SoundPositionMode = SoundPositionModes.Panning,
            .AbsFileToPlay = mTempFile
        }
    End Function


    Private Function Item(Of T As PlayerAction)(name As String) As T
        Return CType(mList.Items.Single(Function(a) a.Name = name), T)
    End Function


    Private Sub Play(name As String, command As ManualStarts)
        Dim interrupt = If(command = ManualStarts.PlayNext, ExecutionTypes.MainContinuePrev, ExecutionTypes.MainStopPrev)
        mDriver.Play(Item(Of PlayerAction)(name), interrupt, command)
    End Sub


    ''' <summary>
    ''' Wait until the player plays, then read where it was put [ms].
    ''' </summary>
    Private Function PlayedPosition(name As String) As Double
        Assert.IsTrue(SpinWait.SpinUntil(Function() IsInputStarted(mLeft), 5000), "The file does not play.")

        Dim file = Item(Of PlayerActionFile)(name)
        file.UpdatePlayPosition()

        Return file.PlayPosition.TotalMilliseconds
    End Function


    ''' <summary>
    ''' True when an input of the mixer of the output's device has started.
    ''' </summary>
    Private Shared Function IsInputStarted(output As TestFailingOutputInterface) As Boolean
        Dim player As TestFailingWavePlayer

        SyncLock output.Players
            player = output.Players.LastOrDefault()
        End SyncLock

        Dim mixer = TryCast(player?.Provider, DeviceMixer)

        Return mixer IsNot Nothing AndAlso mixer.Inputs.Any(Function(i) i.IsStarted)
    End Function


    ''' <summary>
    ''' The file has played to the given position [ms]: the next tick sees it there.
    ''' </summary>
    Private Sub MoveTo(name As String, positionMs As Double)
        Item(Of PlayerActionFile)(name).PlayPosition = TimeSpan.FromMilliseconds(positionMs)
        mDriver.Tick(100)
    End Sub


    ''' <summary>
    ''' The level the output plays on its device channel now: the last sample of the second of two reads from the
    ''' output's device (an effect's update glides over both).
    ''' </summary>
    Private Shared Function LastSampleLevel(output As TestFailingOutputInterface, deviceChannel As Integer) As Single
        Dim provider = output.Players.Last().Provider
        ' 20 ms of two float channels
        Dim buffer = New Byte(882 * 2 * 4 - 1) {}
        provider.Read(buffer, 0, buffer.Length)
        provider.Read(buffer, 0, buffer.Length)

        Return Math.Abs(BitConverter.ToSingle(buffer, buffer.Length - 8 + (deviceChannel - 1) * 4))
    End Function


    ''' <summary>
    ''' The levels of the two physical channels since the last read.
    ''' </summary>
    Private Function ReadLevels() As OutputLevel()
        Return mStorage.Physical.Select(Function(p) p.LevelMeter.ReadAndReset()).ToArray()
    End Function


    ''' <summary>
    ''' Read both outputs past the glide to their current gains (two reads), then the levels of one more read of each.
    ''' </summary>
    Private Function MeasureLevels() As OutputLevel()
        ReadOutput(mLeft)
        ReadOutput(mRight)
        ReadOutput(mLeft)
        ReadOutput(mRight)
        ReadLevels()
        ReadOutput(mLeft)
        ReadOutput(mRight)

        Return ReadLevels()
    End Function


    ''' <summary>
    ''' One read of 20 ms from the output's device.
    ''' </summary>
    Private Shared Sub ReadOutput(output As TestFailingOutputInterface)
        Dim buffer = New Byte(882 * 2 * 4 - 1) {}
        output.Players.Last().Provider.Read(buffer, 0, buffer.Length)
    End Sub

#End Region

End Class

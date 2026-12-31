Imports System.Globalization
Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports NextPlayer


<TestClass>
<TestCategory("Output mixer")>
Public Class OutputDeviceHostsTest

#Region " Helper class PlayerEvents "

    ''' <summary>
    ''' Records the events of one player.
    ''' </summary>
    Private NotInheritable Class PlayerEvents

        Public ReadOnly Property Opened As New AutoResetEvent(False)


        Public ReadOnly Property Failed As New AutoResetEvent(False)


        Public ReadOnly Property Ended As New AutoResetEvent(False)


        Public Property Reason As String


        Public Sub New(pl As NAudioPlayer)
            AddHandler pl.MediaOpened, Sub(s, a) Opened.Set()
            AddHandler pl.MediaFailed,
                Sub(s, a)
                    Reason = a.Reason
                    Failed.Set()
                End Sub
            AddHandler pl.MediaEnded, Sub(s, a) Ended.Set()
        End Sub


        ''' <summary>
        ''' Wait for the open to finish; True when the sound opened.
        ''' </summary>
        Public Function WaitOpen() As Boolean
            Dim res = WaitHandle.WaitAny({Opened, Failed}, 5000)
            Assert.AreNotEqual(WaitHandle.WaitTimeout, res, "Neither opened nor failed.")

            Return res = 0
        End Function

    End Class

#End Region


#Region " Constants "

    ''' <summary>
    ''' One output of a level line as the UI smoke tests read it (<c>Get-OutputLevels</c> in
    ''' <c>.claude/tests/ui/smoke-lib.ps1</c>).
    ''' </summary>
    Private Const SmokeLevelPattern As String = "(?<n>\d+) '(?<name>.*?)' (?<peak>[0-9.]+|NaN)/(?<rms>[0-9.]+|NaN)(?=; \d+ '|$)"

#End Region


#Region " Fields "

    Private mLog As TestMessageLog


    Private mHosts As OutputDeviceHosts


    Private mStorage As TestAudioEnvironmentStorage


    ''' <summary>
    ''' The players the test made: disposed after it.
    ''' </summary>
    Private ReadOnly mPlayers As New List(Of NAudioPlayer)()

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig With {.VolumeBlendMilliseconds = 0})
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        OutputDeviceHosts.ResamplingQuality = ResamplingQualities.High
        OutputDeviceHosts.ShowStartWait = OutputDeviceHosts.DefaultShowStartWaitMilliseconds
        mHosts = New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(mHosts)
        mPlayers.Clear()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        For Each pl In mPlayers
            pl.Dispose()
        Next

        mHosts.CloseAll()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        OutputDeviceHosts.ResamplingQuality = ResamplingQualities.High
        OutputDeviceHosts.ShowStartWait = OutputDeviceHosts.DefaultShowStartWaitMilliseconds
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' An environment with one output per given interface, all linked to one logical channel, and a long file.
    ''' </summary>
    Private Sub CreateEnvironment(ParamArray outputs As TestFailingOutputInterface())
        mStorage = New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            mStorage.Physical(idx).AudioInterface = outputs(idx)
            mStorage.Physical(idx).Description = $"Output {idx + 1}"
        Next

        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(mStorage)
        UseFile("0.5 x 200000")
    End Sub


    ''' <summary>
    ''' The samples of every file played from now on (mono, 44.1 kHz).
    ''' </summary>
    Private Shared Sub UseFile(samples As String)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, samples))
    End Sub


    ''' <summary>
    ''' The device players created for the output so far.
    ''' </summary>
    Private Shared Function GetPlayers(output As TestFailingOutputInterface) As List(Of TestFailingWavePlayer)
        SyncLock output.Players
            Return output.Players.ToList()
        End SyncLock
    End Function


    ''' <summary>
    ''' Whether the output's device is open: its last player plays and is not closed.
    ''' </summary>
    Private Shared Function IsPlaying(output As TestFailingOutputInterface) As Boolean
        Dim players = GetPlayers(output)
        If players.Count = 0 Then Return False

        Return players.Last().IsPlaying AndAlso Not players.Last().IsDisposed
    End Function


    ''' <summary>
    ''' Wait until the output's device plays with the given number of players created.
    ''' </summary>
    Private Shared Sub WaitPlaying(output As TestFailingOutputInterface, Optional playerCount As Integer = 1)
        Assert.IsTrue(
            SpinWait.SpinUntil(Function() GetPlayers(output).Count = playerCount AndAlso IsPlaying(output), 5000),
            $"The device '{output.DeviceKey}' does not play with {playerCount} player(s).")
    End Sub


    Private Shared Sub WaitDisposed(player As TestFailingWavePlayer, message As String)
        Assert.IsTrue(SpinWait.SpinUntil(Function() player.IsDisposed, 5000), message)
    End Sub


    ''' <summary>
    ''' The mixer the output's device plays; Nothing before it exists.
    ''' </summary>
    Private Shared Function GetMixer(output As TestFailingOutputInterface) As DeviceMixer
        Return TryCast(GetPlayers(output).FirstOrDefault()?.Provider, DeviceMixer)
    End Function


    ''' <summary>
    ''' What the device would get: one read of the given number of frames from the device player, interleaved.
    ''' </summary>
    Private Shared Function ReadDevice(player As TestFailingWavePlayer, frames As Integer) As Single()
        Dim provider = player.Provider
        Dim bytes = New Byte(frames * provider.WaveFormat.BlockAlign - 1) {}
        Dim count = provider.Read(bytes, 0, bytes.Length)
        Dim samples = New Single(count \ 4 - 1) {}

        For idx = 0 To samples.Length - 1
            samples(idx) = BitConverter.ToSingle(bytes, idx * 4)
        Next

        Return samples
    End Function


    ''' <summary>
    ''' Read the device until the sound has ended.
    ''' </summary>
    Private Shared Sub ReadUntilEnded(player As TestFailingWavePlayer, events As PlayerEvents)
        For reads = 1 To 500
            ReadDevice(player, 441)
            If events.Ended.WaitOne(0) Then Return

            Thread.Sleep(1)
        Next

        Assert.Fail("The sound did not end.")
    End Sub


    ''' <summary>
    ''' A new player of the file on the logical channel, opened and playing.
    ''' </summary>
    Private Function OpenAndPlay(ByRef events As PlayerEvents) As NAudioPlayer
        Dim pl As New NAudioPlayer()
        mPlayers.Add(pl)
        events = New PlayerEvents(pl)

        pl.Open("Any name.wav", mStorage.LastLogicalChannel)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Return pl
    End Function


    Private Function OpenAndPlay() As NAudioPlayer
        Dim events As PlayerEvents = Nothing

        Return OpenAndPlay(events)
    End Function


    ''' <summary>
    ''' A new player of the file for the playlist item of the given name, opened and playing.
    ''' </summary>
    Private Function OpenAndPlayNamed(name As String) As NAudioPlayer
        Dim pl As New NAudioPlayer()
        mPlayers.Add(pl)
        Dim events As New PlayerEvents(pl)
        pl.PlaybackInfo = New AudioPlaybackInfo With {.ActionName = name}

        pl.Open("Any name.wav", mStorage.LastLogicalChannel)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Return pl
    End Function


    ''' <summary>
    ''' Acquire the host of the output and measure how long that took (ms).
    ''' </summary>
    Private Function TimeAcquire(physical As AudioPhysicalChannel, isShowSound As Boolean, ByRef host As OutputDeviceHost) As Long
        Dim watch = Stopwatch.StartNew()
        host = mHosts.Acquire(physical, isShowSound)

        Return watch.ElapsedMilliseconds
    End Function


    ''' <summary>
    ''' The messages in the message list that contain the text.
    ''' </summary>
    Private Function Messages(text As String) As List(Of String)
        Return mLog.AudioErrors.ToArray().Where(Function(m) m.Contains(text)).ToList()
    End Function


    ''' <summary>
    ''' The values of <see cref="OutputDeviceHosts.IsResampling"/> at each of its changes, from now on.
    ''' </summary>
    Private Function RecordResampling() As List(Of Boolean)
        Dim changes As New List(Of Boolean)()

        AddHandler mHosts.PropertyChanged,
            Sub(sender, args)
                If args.PropertyName <> NameOf(OutputDeviceHosts.IsResampling) Then Return

                SyncLock changes
                    changes.Add(mHosts.IsResampling)
                End SyncLock
            End Sub

        Return changes
    End Function


    Private Shared Function Snapshot(changes As List(Of Boolean)) As Boolean()
        SyncLock changes
            Return changes.ToArray()
        End SyncLock
    End Function


    ''' <summary>
    ''' The peak and RMS of one channel of interleaved samples, computed as the device mixer measures.
    ''' </summary>
    Private Shared Function LevelOf(samples As Single(), channel As Integer, channels As Integer) As OutputLevel
        Dim frames = samples.Length \ channels
        Dim peak = 0F
        Dim sum = 0.0

        For frameIdx = 0 To frames - 1
            Dim sample = samples(frameIdx * channels + channel)
            peak = Math.Max(peak, Math.Abs(sample))
            sum += CDbl(sample) * sample
        Next

        Return New OutputLevel(peak, CSng(Math.Sqrt(sum / frames)))
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub OutputDeviceHosts_KeepOpen_SharedDeviceOpensBetweenShows()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        CreateEnvironment(sharedOutput)

        mHosts.KeepsSharedDevicesOpen = True

        WaitPlaying(sharedOutput)
        Assert.IsTrue(SpinWait.SpinUntil(Function() sharedOutput.IsDeviceInUse, 5000), "The device is not in use.")

        Thread.Sleep(200)

        Assert.AreEqual(1, GetPlayers(sharedOutput).Count)
        Assert.IsTrue(IsPlaying(sharedOutput), "The device was closed.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_KeepOpen_ExclusiveDeviceNotOpened()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        Dim exclusiveOutput As New TestFailingOutputInterface With {.DeviceKey = "Exclusive", .IsExclusive = True}
        CreateEnvironment(sharedOutput, exclusiveOutput)

        mHosts.KeepsSharedDevicesOpen = True

        WaitPlaying(sharedOutput)
        Thread.Sleep(200)

        Assert.AreEqual(0, GetPlayers(exclusiveOutput).Count)
        Assert.IsFalse(exclusiveOutput.IsDeviceInUse)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ShowEndsWhileKeptOpen_ExclusiveClosedSharedKept()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        Dim exclusiveOutput As New TestFailingOutputInterface With {.DeviceKey = "Exclusive", .IsExclusive = True}
        CreateEnvironment(sharedOutput, exclusiveOutput)
        mHosts.KeepsSharedDevicesOpen = True
        mHosts.IsShowRunning = True
        WaitPlaying(sharedOutput)
        WaitPlaying(exclusiveOutput)
        Dim exclusiveDevice = GetPlayers(exclusiveOutput).Single()

        mHosts.IsShowRunning = False

        WaitDisposed(exclusiveDevice, "The exclusive device stays open.")
        Assert.IsTrue(
            SpinWait.SpinUntil(Function() Not exclusiveOutput.IsDeviceInUse, 5000), "The exclusive device is in use.")

        Thread.Sleep(200)

        Assert.AreEqual(1, GetPlayers(sharedOutput).Count)
        Assert.IsTrue(IsPlaying(sharedOutput), "The shared device was closed.")
        Assert.IsTrue(sharedOutput.IsDeviceInUse)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_KeepOpenSwitchedOff_IdleDeviceClosed()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        CreateEnvironment(sharedOutput)
        mHosts.KeepsSharedDevicesOpen = True
        WaitPlaying(sharedOutput)
        Dim device = GetPlayers(sharedOutput).Single()

        mHosts.KeepsSharedDevicesOpen = False

        WaitDisposed(device, "The device stays open.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() Not sharedOutput.IsDeviceInUse, 5000), "The device is in use.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_KeepOpenSwitchedOffDuringShow_ClosedAtShowEnd()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        CreateEnvironment(sharedOutput)
        mHosts.KeepsSharedDevicesOpen = True
        mHosts.IsShowRunning = True
        WaitPlaying(sharedOutput)
        Dim device = GetPlayers(sharedOutput).Single()

        mHosts.KeepsSharedDevicesOpen = False
        Thread.Sleep(200)

        Assert.IsFalse(device.IsDisposed, "The device closed during the show.")

        mHosts.IsShowRunning = False

        WaitDisposed(device, "The device stays open after the show.")
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_FileEndsWhileKeptOpen_DeviceStaysOpen()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        CreateEnvironment(sharedOutput)
        UseFile("0.5 x 1000")
        mHosts.KeepsSharedDevicesOpen = True
        WaitPlaying(sharedOutput)
        Dim device = GetPlayers(sharedOutput).Single()
        Dim events As PlayerEvents = Nothing
        OpenAndPlay(events)

        ReadUntilEnded(device, events)
        Thread.Sleep(300)

        Assert.AreEqual(1, GetPlayers(sharedOutput).Count)
        Assert.IsFalse(device.IsDisposed, "The device closed after the file.")
        Assert.IsTrue(device.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_RefreshAfterOutputDisabled_IdleHostClosed()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B"}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        WaitPlaying(outputA)
        WaitPlaying(outputB)
        Dim deviceB = GetPlayers(outputB).Single()

        mStorage.Physical(1).IsEnabled = False
        mHosts.Refresh(False)

        WaitDisposed(deviceB, "The device of the disabled output stays open.")
        Assert.AreEqual(1, GetPlayers(outputA).Count)
        Assert.IsTrue(IsPlaying(outputA), "The device still used was closed.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_RefreshDevicesChanged_KeptDeviceOpenedAnew()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared"}
        CreateEnvironment(sharedOutput)
        mHosts.KeepsSharedDevicesOpen = True
        WaitPlaying(sharedOutput)

        mHosts.Refresh(True)

        WaitPlaying(sharedOutput, 2)
        Assert.IsTrue(GetPlayers(sharedOutput)(0).IsDisposed, "The first device was not closed.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_KeptDeviceFailsToOpen_RetriedOnlyWhenDevicesChanged()
        Dim sharedOutput As New TestFailingOutputInterface With {.DeviceKey = "Shared", .ThrowOnInit = True}
        CreateEnvironment(sharedOutput)
        mHosts.KeepsSharedDevicesOpen = True
        Assert.IsTrue(SpinWait.SpinUntil(Function() GetPlayers(sharedOutput).Count = 1, 5000), "The device was not tried.")
        WaitDisposed(GetPlayers(sharedOutput).Single(), "The failed device was not closed.")

        mHosts.Refresh(False)
        Thread.Sleep(300)

        Assert.AreEqual(1, GetPlayers(sharedOutput).Count, "The failed device was tried again.")

        mHosts.Refresh(True)

        Assert.IsTrue(SpinWait.SpinUntil(Function() GetPlayers(sharedOutput).Count = 2, 5000), "The device was not tried again.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_OutputAddedDuringShow_OpenedByRefresh()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        CreateEnvironment(outputA)
        mHosts.IsShowRunning = True
        WaitPlaying(outputA)
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B"}
        Dim added = mStorage.Physical.CreateNewChannel()
        added.AudioInterface = outputB

        mHosts.Refresh(False)

        WaitPlaying(outputB)
        Assert.AreEqual(1, GetPlayers(outputA).Count)
        Assert.IsTrue(IsPlaying(outputA))
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ShowSound_WaitsForSlowDeviceOfShowStart()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 600}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(outputB.IsDeviceInUse, $"Returned after {elapsed} ms, before the slow device opened.")
        Assert.IsTrue(elapsed >= 450, $"Returned after {elapsed} ms.")
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_SlowDeviceBeyondShowStartWait_ShowSoundGoesAhead()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 2000}
        CreateEnvironment(outputA, outputB)
        OutputDeviceHosts.ShowStartWait = 300
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(elapsed >= 250 AndAlso elapsed < 1500, $"Returned after {elapsed} ms.")
        Assert.IsFalse(outputB.IsDeviceInUse, "The slow device is open already.")
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_SlowDeviceBeyondDefaultWait_ShowSoundGoesAheadAfterWait()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 2500}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(elapsed >= 1400 AndAlso elapsed < 2300, $"Returned after {elapsed} ms.")
        Assert.IsFalse(outputB.IsDeviceInUse, "The slow device is open already.")
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_HostOpens_OutputsGetDeviceRate()
        Dim output1 As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        Dim output2 As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        CreateEnvironment(output1, output2)

        mHosts.IsShowRunning = True

        Assert.IsTrue(
            SpinWait.SpinUntil(Function() output1.DeviceSampleRate = 48000 AndAlso output2.DeviceSampleRate = 48000, 5000),
            "The outputs do not know the rate of their device.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_Refresh_RateReadWithoutOpening()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 44100}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .IsUnavailable = True}
        CreateEnvironment(outputA, outputB)

        mHosts.Refresh(False)

        Assert.AreEqual(44100, outputA.DeviceSampleRate)
        Assert.AreEqual(0, outputB.DeviceSampleRate)
        Assert.AreEqual(0, GetPlayers(outputA).Count)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ControlPanelWhileOpen_OpensOnHostThread()
        Dim output1 As New TestFailingOutputInterface With {.DeviceKey = "A", .IsExclusive = True}
        Dim output2 As New TestFailingOutputInterface With {.DeviceKey = "A", .IsExclusive = True}
        CreateEnvironment(output1, output2)
        mHosts.IsShowRunning = True
        WaitPlaying(output1)
        Dim threadName As String = Nothing
        output1.ControlPanelAction = Sub() threadName = Thread.CurrentThread.Name

        Assert.IsTrue(mHosts.ShowControlPanel(output2))
        Assert.IsTrue(SpinWait.SpinUntil(Function() threadName IsNot Nothing, 5000), "The panel did not open.")
        Assert.AreEqual(1, output1.ControlPanelCount)
        Assert.AreEqual("Output device host", threadName)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ControlPanelNoHost_False()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .IsExclusive = True}
        CreateEnvironment(output)

        Assert.IsFalse(mHosts.ShowControlPanel(output))
        Assert.AreEqual(0, output.ControlPanelCount)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ShowStartWaitZero_ShowSoundWaitsOnlyForItsDevice()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 1000}
        CreateEnvironment(outputA, outputB)
        OutputDeviceHosts.ShowStartWait = 0
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(elapsed < 500, $"Returned after {elapsed} ms.")
        Assert.IsFalse(outputB.IsDeviceInUse, "The slow device is open already.")
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    <DataRow(-5, 0)>
    <DataRow(800, 800)>
    <DataRow(99999, 5000)>
    Public Sub OutputDeviceHosts_ShowStartWait_Limited(value As Integer, expected As Integer)
        OutputDeviceHosts.ShowStartWait = value

        Assert.AreEqual(expected, OutputDeviceHosts.ShowStartWait)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_OtherDeviceFailsToOpen_ShowSoundNotHeld()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 300, .ThrowOnInit = True}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(elapsed < 1500, $"Returned after {elapsed} ms.")
        Assert.IsTrue(host.IsOpen)
        Assert.IsFalse(outputB.IsDeviceInUse)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_NotShowSound_DoesNotWaitForOthers()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 1000}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), False, host)

        Assert.IsTrue(elapsed < 500, $"Returned after {elapsed} ms.")
        Assert.IsFalse(outputB.IsDeviceInUse, "The slow device is open already.")
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ShowSoundBeforeShowStart_OpensAllKeptUntilShowState()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 600}
        CreateEnvironment(outputA, outputB)
        Dim host As OutputDeviceHost = Nothing

        Dim elapsed = TimeAcquire(mStorage.Physical(0), True, host)

        Assert.IsTrue(outputB.IsDeviceInUse, $"Returned after {elapsed} ms, before the other device opened.")
        Assert.IsTrue(elapsed >= 450, $"Returned after {elapsed} ms.")
        Assert.AreEqual(1, GetPlayers(outputB).Count)

        Dim deviceA = GetPlayers(outputA).Single()
        Dim deviceB = GetPlayers(outputB).Single()
        mHosts.Release(host)
        Thread.Sleep(200)

        ' Kept until the window reports the show's state, here that no show runs
        Assert.IsFalse(deviceA.IsDisposed, "The device of the sound closed before the show state came.")
        Assert.IsFalse(deviceB.IsDisposed, "The other device closed before the show state came.")

        mHosts.IsShowRunning = False

        WaitDisposed(deviceA, "The device of the sound stays open.")
        WaitDisposed(deviceB, "The other device stays open.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_AllOpen_NextShowSoundsAtOnce()
        Dim outputA As New TestFailingOutputInterface With {.DeviceKey = "A"}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .OpenDelayMilliseconds = 400}
        CreateEnvironment(outputA, outputB)
        mHosts.IsShowRunning = True
        Dim first As OutputDeviceHost = Nothing
        Dim second As OutputDeviceHost = Nothing
        Dim third As OutputDeviceHost = Nothing
        TimeAcquire(mStorage.Physical(0), True, first)

        Dim elapsedA = TimeAcquire(mStorage.Physical(0), True, second)
        Dim elapsedB = TimeAcquire(mStorage.Physical(1), True, third)

        Assert.IsTrue(elapsedA < 200, $"Returned after {elapsedA} ms.")
        Assert.IsTrue(elapsedB < 200, $"Returned after {elapsedB} ms.")

        mHosts.Release(first)
        mHosts.Release(second)
        mHosts.Release(third)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ResampledFiles_OneMessagePerDeviceAndShow()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        CreateEnvironment(output)
        mHosts.IsShowRunning = True

        OpenAndPlay()
        OpenAndPlay()

        CollectionAssert.AreEqual(
            {"Sounds at 44100 Hz are resampled to 48000 Hz for the output device of 'Output 1'."},
            Messages("resampled"))

        mHosts.IsShowRunning = False
        mHosts.IsShowRunning = True
        OpenAndPlay()

        Assert.AreEqual(2, Messages("resampled to 48000 Hz").Count)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ResampledFile_IsResamplingWhileAttached()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        CreateEnvironment(output)
        UseFile("0.5 x 1000")
        Dim changes = RecordResampling()

        Assert.IsFalse(mHosts.IsResampling)

        Dim events As PlayerEvents = Nothing
        OpenAndPlay(events)

        Assert.IsTrue(mHosts.IsResampling)
        CollectionAssert.AreEqual({True}, Snapshot(changes))

        ReadUntilEnded(GetPlayers(output).Single(), events)

        Assert.IsTrue(SpinWait.SpinUntil(Function() Not mHosts.IsResampling, 5000), "Still resampling.")
        CollectionAssert.AreEqual({True, False}, Snapshot(changes))
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_SameRate_NotResampling()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A"}
        CreateEnvironment(output)
        Dim changes = RecordResampling()

        OpenAndPlay()

        Dim mixInput = GetMixer(output).Inputs.Single()
        Assert.IsFalse(mHosts.IsResampling)
        Assert.AreEqual(0, Snapshot(changes).Length)
        Assert.AreEqual(0, Messages("resampled").Count)
        Assert.AreEqual(0, mixInput.ResampledRate)
        Assert.AreEqual(0, mixInput.ResamplerTaps)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_VoiceFeedbackResampled_NoMessage()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        CreateEnvironment(output)
        Dim voice As New NAudioPlayer()
        mPlayers.Add(voice)
        Dim events As New PlayerEvents(voice)

        ' Two seconds of 16-bit mono silence at 44.1 kHz, as the speech synthesizer gives
        voice.PlayAndForget(New MemoryStream(New Byte(176399) {}), mStorage.LastLogicalChannel)

        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Assert.IsTrue(mHosts.IsResampling, "The voice feedback is not resampled.")
        Assert.AreEqual(0, Messages("resampled").Count)

        OpenAndPlay()

        Assert.AreEqual(1, Messages("resampled").Count)
    End Sub


    <TestMethod>
    <DataRow(ResamplingQualities.Fast, SincResampler.FastTaps)>
    <DataRow(ResamplingQualities.High, SincResampler.HighQualityTaps)>
    Public Sub DeviceInput_ResamplingQuality_FilterLength(quality As ResamplingQualities, taps As Integer)
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .HostSampleRate = 48000}
        CreateEnvironment(output)
        OutputDeviceHosts.ResamplingQuality = quality

        OpenAndPlay()

        Assert.AreEqual(taps, GetMixer(output).Inputs.Single().ResamplerTaps)
    End Sub


    <TestMethod>
    Public Sub OutputLevelLog_HostedDevice_LineAsTheSmokeTestsReadIt()
        Dim outputs = {
            New TestFailingOutputInterface With {.DeviceKey = "Stereo", .Channels = 2},
            New TestFailingOutputInterface With {.DeviceKey = "Stereo", .Channels = 2}
        }
        CreateEnvironment(outputs)
        mStorage.Physical(0).Description = "Left"
        mStorage.Physical(1).Description = "Right"
        mStorage.Physical(1).DeviceChannel = 2
        OpenAndPlay()
        Dim device = GetPlayers(outputs(0)).Single()
        Dim isBothSounding = False

        For reads = 1 To 200
            Dim samples = ReadDevice(device, 441)
            isBothSounding = samples(samples.Length - 2) <> 0F AndAlso samples(samples.Length - 1) <> 0F

            If isBothSounding Then
                Exit For
            End If
        Next

        Assert.IsTrue(isBothSounding, "The file does not sound on both channels.")

        mStorage.Physical(0).LevelMeter.ReadAndReset()
        mStorage.Physical(1).LevelMeter.ReadAndReset()
        Dim block = ReadDevice(device, 441)
        Dim left = LevelOf(block, 0, 2)
        Dim right = LevelOf(block, 1, 2)
        Dim isSounding = False

        Dim line = OutputLevelLog.ReadLevels(mStorage.Physical, isSounding)

        Assert.AreEqual($"1 'Left' {left.ToString()}; 2 'Right' {right.ToString()}", line)
        Assert.IsTrue(isSounding)
        Assert.IsTrue(left.Peak > 0 AndAlso right.Peak > 0)

        Dim found = Regex.Matches(line, SmokeLevelPattern)

        Assert.AreEqual(2, found.Count)
        Assert.AreEqual("1", found(0).Groups("n").Value)
        Assert.AreEqual("Left", found(0).Groups("name").Value)
        Assert.AreEqual(CDbl(left.Peak), Double.Parse(found(0).Groups("peak").Value, CultureInfo.InvariantCulture), 0.00005)
        Assert.AreEqual(CDbl(left.Rms), Double.Parse(found(0).Groups("rms").Value, CultureInfo.InvariantCulture), 0.00005)
        Assert.AreEqual("2", found(1).Groups("n").Value)
        Assert.AreEqual("Right", found(1).Groups("name").Value)
        Assert.AreEqual(CDbl(right.Peak), Double.Parse(found(1).Groups("peak").Value, CultureInfo.InvariantCulture), 0.00005)
        Assert.AreEqual(CDbl(right.Rms), Double.Parse(found(1).Groups("rms").Value, CultureInfo.InvariantCulture), 0.00005)

        Dim isSoundingAfter = False

        Dim silent = OutputLevelLog.ReadLevels(mStorage.Physical, isSoundingAfter)

        Assert.AreEqual("1 'Left' 0.0000/0.0000; 2 'Right' 0.0000/0.0000", silent)
        Assert.IsFalse(isSoundingAfter)
    End Sub


    <TestMethod>
    Public Sub OutputLevelReader_TwoLoudFilesOnOneOutput_Clipped()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A"}
        CreateEnvironment(output)
        UseFile("0.8 x 200000")

        Using reader As New OutputLevelReader(mStorage.Physical(0), Function(id) Nothing)
            reader.Update()

            Assert.IsFalse(reader.IsClipped)

            OpenAndPlay()
            OpenAndPlay()
            Dim device = GetPlayers(output).Single()
            Dim isFullScale = False

            For reads = 1 To 200
                isFullScale = ReadDevice(device, 441).Any(Function(v) v >= 1.0F)

                If isFullScale Then
                    Exit For
                End If
            Next

            Assert.IsTrue(isFullScale, "The mix did not reach full scale.")

            reader.Update()

            Assert.IsTrue(reader.IsClipped)
            Assert.IsTrue(mStorage.Physical(0).LevelMeter.ClippedSamples > 0)
        End Using
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_TwoLoudItemsClip_MessageAndListNameThem()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A"}
        CreateEnvironment(output)
        UseFile("0.8 x 200000")
        mHosts.IsShowRunning = True

        OpenAndPlayNamed("Loud A")
        OpenAndPlayNamed("Loud B")
        Dim device = GetPlayers(output).Single()
        Dim isFullScale = False

        For reads = 1 To 200
            isFullScale = ReadDevice(device, 441).Any(Function(v) v >= 1.0F)

            If isFullScale Then
                Exit For
            End If
        Next

        Assert.IsTrue(isFullScale, "The mix did not reach full scale.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() Messages("is clipping").Count = 1, 3000), "No message.")
        StringAssert.Contains(Messages("is clipping")(0), "while 'Loud A', 'Loud B' play")
        Assert.IsTrue(SpinWait.SpinUntil(Function() mHosts.ClippedOutputs.Count = 1, 3000), "Not listed.")
        CollectionAssert.AreEqual({"Loud A", "Loud B"}, mHosts.ClippedOutputs(0).ItemNames.ToArray())
        Assert.AreEqual("'Loud A', 'Loud B'", mHosts.ClippedOutputs(0).ItemText)
    End Sub


    <TestMethod>
    <DataRow(2, 2)>
    <DataRow(3, 3)>
    Public Sub OutputDeviceHost_WaveOutBuffers_HeldReads(buffers As Integer, heldReads As Integer)
        Using player As New WaveOutEvent With {.NumberOfBuffers = buffers}
            Assert.AreEqual(heldReads, OutputDeviceHost.GetHeldReads(player))
        End Using
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_OtherPlayer_TwoHeldReads()
        Assert.AreEqual(2, OutputDeviceHost.GetHeldReads(New TestFailingWavePlayer()))
        Assert.AreEqual(2, OutputDeviceHost.GetHeldReads(Nothing))
    End Sub

#End Region

End Class

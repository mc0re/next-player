Imports System.Threading
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("Output mixer")>
Public Class OutputDeviceHostTest

#Region " Helper class PlayerEvents "

    ''' <summary>
    ''' Records the events of one player.
    ''' </summary>
    Private NotInheritable Class PlayerEvents

        Public ReadOnly Property Opened As New AutoResetEvent(False)


        Public ReadOnly Property Failed As New AutoResetEvent(False)


        Public ReadOnly Property Ended As New AutoResetEvent(False)


        Public Property Reason As String


        Public Property EndError As String


        Public Sub New(pl As NAudioPlayer)
            AddHandler pl.MediaOpened, Sub(s, a) Opened.Set()
            AddHandler pl.MediaFailed,
                Sub(s, a)
                    Reason = a.Reason
                    Failed.Set()
                End Sub
            AddHandler pl.MediaEnded,
                Sub(s, a)
                    EndError = a.ErrorMessage
                    Ended.Set()
                End Sub
        End Sub


        ''' <summary>
        ''' Wait for the open to finish; True when the file opened.
        ''' </summary>
        Public Function WaitOpen() As Boolean
            Dim res = WaitHandle.WaitAny({Opened, Failed}, 5000)
            Assert.AreNotEqual(WaitHandle.WaitTimeout, res, "Neither opened nor failed.")

            Return res = 0
        End Function

    End Class

#End Region


#Region " Fields "

    Private mLog As TestMessageLog


    Private mHosts As OutputDeviceHosts


    Private mStorage As TestAudioEnvironmentStorage

#End Region


#Region " Init and clean-up "

    <ClassCleanup>
    Public Shared Sub CleanupClass()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig With {.VolumeBlendMilliseconds = 0})
        InterfaceMapper.SetInstance(Of ITestDataWriter)(Nothing)
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        mHosts = New OutputDeviceHosts()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(mHosts)
        InterfaceMapper.SetType(Of IAudioOutputInterface, TestMonoOutputInterface)()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        mHosts.CloseAll()
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(Nothing)
        AudioPhysicalChannel.StopAllTestSounds()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' Two outputs of one hosted stereo device, each with a link of its own; the host opens the device with the first.
    ''' </summary>
    Private Function CreateDevice(Optional samples As String = "0.5 x 200000") As TestFailingOutputInterface()
        Dim outputs = {
            New TestFailingOutputInterface With {.DeviceKey = "Test device", .Channels = 2},
            New TestFailingOutputInterface With {.DeviceKey = "Test device", .Channels = 2}
        }

        mStorage = New TestAudioEnvironmentStorage("1;1")
        mStorage.Physical(0).AudioInterface = outputs(0)
        mStorage.Physical(1).AudioInterface = outputs(1)
        mStorage.Physical(1).DeviceChannel = 2
        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(mStorage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, samples))

        Return outputs
    End Function


    ''' <summary>
    ''' What the device would get: one read of the given number of frames from the provider of the output's player.
    ''' </summary>
    Private Shared Function ReadDevice(output As TestFailingOutputInterface, frames As Integer) As Single()
        Return ReadDevice(output.Players.Single(), frames)
    End Function


    ''' <summary>
    ''' What the device would get: one read of the given number of frames from the provider of the device player.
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
    ''' Read the device until the condition holds for the last read; all samples read, interleaved.
    ''' </summary>
    Private Shared Function ReadUntil(
            output As TestFailingOutputInterface,
            condition As Func(Of Single(), Boolean),
            Optional maxReads As Integer = 200) As List(Of Single)

        Dim all As New List(Of Single)()
        Dim last = New Single() {}

        For reads = 1 To maxReads
            last = ReadDevice(output, 441)
            all.AddRange(last)
            If condition(last) Then Return all

            Thread.Sleep(1)
        Next

        Assert.IsTrue(condition(last), "The condition did not become true.")

        Return all
    End Function


    ''' <summary>
    ''' The value of the given channel (1 or 2) in the last frame of the samples; 0 when there is none.
    ''' </summary>
    Private Shared Function LastFrame(samples As IList(Of Single), channel As Integer) As Single
        Return If(samples.Count < 2, 0F, samples(samples.Count - 3 + channel))
    End Function


    ''' <summary>
    ''' The largest absolute value of channel 1 of the interleaved stereo samples.
    ''' </summary>
    Private Shared Function PeakOfChannel1(samples As Single(), stride As Integer) As Single
        Dim peak = 0F

        For idx = 0 To samples.Length - 1 Step stride
            peak = Math.Max(peak, Math.Abs(samples(idx)))
        Next

        Return peak
    End Function


    ''' <summary>
    ''' The mixer of the device player of the output; Nothing before it exists.
    ''' </summary>
    Private Shared Function GetMixer(output As TestFailingOutputInterface) As DeviceMixer
        Dim list As List(Of TestFailingWavePlayer)

        SyncLock output.Players
            list = output.Players.ToList()
        End SyncLock

        Return TryCast(list.FirstOrDefault()?.Provider, DeviceMixer)
    End Function


    ''' <summary>
    ''' The number of inputs in the mix of the output's device; -1 before the device exists.
    ''' </summary>
    Private Shared Function CountInputs(output As TestFailingOutputInterface) As Integer
        Dim mixer = GetMixer(output)

        Return If(mixer Is Nothing, -1, mixer.Inputs.Count)
    End Function


    ''' <summary>
    ''' A new player of the file on the first logical channel, opened and playing.
    ''' </summary>
    Private Function OpenAndPlay(ByRef events As PlayerEvents) As NAudioPlayer
        Dim pl As New NAudioPlayer()
        events = New PlayerEvents(pl)

        pl.Open("Any name.wav", mStorage.LastLogicalChannel)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Return pl
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub NAudioPlayer_TwoLinksTwoFiles_OneDeviceInit()
        Dim outputs = CreateDevice()
        Dim events1 As PlayerEvents = Nothing
        Dim events2 As PlayerEvents = Nothing
        Dim pl1 = OpenAndPlay(events1)
        Dim pl2 = OpenAndPlay(events2)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F AndAlso LastFrame(s, 2) <> 0F)

        Assert.AreEqual(1, outputs(0).Players.Count)
        Assert.AreEqual(1, outputs(0).Players.Single().InitCount)
        Assert.AreEqual(0, outputs(1).Players.Count)

        Dim mixer = TryCast(outputs(0).Players.Single().Provider, DeviceMixer)
        Assert.IsNotNull(mixer, "The device does not play a mixer.")
        Assert.AreEqual(2, mixer.Inputs.Count)
        Assert.IsTrue(mixer.Inputs.All(Function(i) i.LinkCount = 2))

        pl1.Dispose()
        pl2.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ShowNotRunning_HostClosedAfterEnd()
        Dim outputs = CreateDevice("0.5 x 1000")
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) events.Ended.WaitOne(0))

        ' The window reports that no show runs: the device the sound opened is released
        mHosts.IsShowRunning = False

        Dim device = outputs(0).Players.Single()
        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "The device stays open.")
        Assert.IsTrue(device.IsStopped)
        Assert.IsTrue(SpinWait.SpinUntil(Function() Not outputs(0).IsDeviceInUse, 5000), "The device is in use.")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ShowRunning_HostKeptUntilShowEnds()
        Dim outputs = CreateDevice("0.5 x 1000")
        mHosts.IsShowRunning = True
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) events.Ended.WaitOne(0))
        pl.Dispose()
        Thread.Sleep(300)

        Dim device = outputs(0).Players.Single()
        Assert.IsFalse(device.IsDisposed, "The device closed during the show.")
        Assert.IsTrue(outputs(0).IsDeviceInUse)

        mHosts.IsShowRunning = False

        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "The device stays open.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() Not outputs(0).IsDeviceInUse, 5000), "The device is in use.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ShowStarts_OpensDevicesInBackground()
        Dim outputs = CreateDevice()

        mHosts.IsShowRunning = True

        Assert.IsTrue(
            SpinWait.SpinUntil(Function() outputs(0).Players.Count = 1 AndAlso outputs(0).Players(0).IsPlaying, 5000),
            "The device does not play.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).IsDeviceInUse AndAlso outputs(1).IsDeviceInUse, 5000))

        Dim device = outputs(0).Players.Single()
        mHosts.IsShowRunning = False

        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "The device stays open.")
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_Hosted_PauseSilentResumeSounds()
        Dim outputs = CreateDevice()
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)
        pl.Pause()
        ReadUntil(outputs(0), Function(s) s.All(Function(v) v = 0F))

        Assert.IsTrue(outputs(0).Players.Single().IsPlaying)

        pl.Play()
        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) > 0.1F)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_Hosted_StopEndsAfterFadeWithoutStep()
        Dim outputs = CreateDevice()
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) > 0.1F)
        pl.Stop()

        Dim samples = ReadUntil(outputs(0), Function(s) events.Ended.WaitOne(0))

        For idx = 2 To samples.Count - 1 Step 2
            Assert.IsTrue(
                Math.Abs(samples(idx) - samples(idx - 2)) <= 0.002F,
                $"Step at sample {idx}: {samples(idx - 2)} to {samples(idx)}.")
        Next

        Assert.AreEqual(0F, samples(samples.Count - 2))
        Assert.IsNull(events.EndError)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_HostedSeek_ReadBackAndApplied()
        Dim outputs = CreateDevice("0.1 x 44100; 0.9 x 44100")
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        Dim samples = ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)
        Dim before = LastFrame(samples, 1)

        pl.Position = TimeSpan.FromSeconds(1)

        Assert.IsTrue(SpinWait.SpinUntil(Function() pl.Position >= TimeSpan.FromSeconds(1), 5000), "The position is not read back.")
        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) > 5 * before)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_HostDeviceFails_FilesEndWithError()
        Dim outputs = CreateDevice()
        Dim events1 As PlayerEvents = Nothing
        Dim events2 As PlayerEvents = Nothing
        Dim pl1 = OpenAndPlay(events1)
        Dim pl2 = OpenAndPlay(events2)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        Dim device = outputs(0).Players.Single()
        device.Fail(New InvalidOperationException("Unplugged"))

        Assert.IsTrue(events1.Ended.WaitOne(5000), "The first file did not end.")
        Assert.IsTrue(events2.Ended.WaitOne(5000), "The second file did not end.")
        StringAssert.Contains(events1.EndError, "Unplugged")
        StringAssert.Contains(events2.EndError, "Unplugged")
        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "The device stays open.")

        Assert.IsTrue(SpinWait.SpinUntil(Function() CountStoppedMessages() > 0, 5000), "No message.")
        Thread.Sleep(200)
        Assert.AreEqual(1, CountStoppedMessages())

        Dim events3 As PlayerEvents = Nothing
        Dim pl3 = OpenAndPlay(events3)

        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = 2, 5000), "No new device.")

        pl1.Dispose()
        pl2.Dispose()
        pl3.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_HostedDeviceUnavailable_FailsWithMessage()
        Dim outputs = CreateDevice()
        outputs(0).IsUnavailable = True
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", mStorage.LastLogicalChannel)

        Assert.IsFalse(events.WaitOpen())
        Assert.AreEqual(2, mLog.AudioErrors.Where(Function(m) m.Contains("cannot be opened")).Count())

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_Clipping_OneMessagePerOutputPerShow()
        CreateDevice()
        mHosts.IsShowRunning = True

        mStorage.Physical(0).LevelMeter.AddClipped(5)

        Assert.IsTrue(SpinWait.SpinUntil(Function() CountClippingMessages() = 1, 3000), "No message.")

        mStorage.Physical(0).LevelMeter.AddClipped(5)
        Thread.Sleep(1200)

        Assert.AreEqual(1, CountClippingMessages())

        mHosts.IsShowRunning = False

        Assert.AreEqual(0L, mStorage.Physical(0).LevelMeter.ClippedSamples)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_Clipping_ClippedOutputsLatchedForShow()
        CreateDevice()
        mHosts.IsShowRunning = True
        Dim changes = 0

        AddHandler mHosts.PropertyChanged,
            Sub(s, a)
                If a.PropertyName = NameOf(OutputDeviceHosts.ClippedOutputs) Then
                    Interlocked.Increment(changes)
                End If
            End Sub

        mStorage.Physical(0).LevelMeter.AddClipped(5)

        Assert.IsTrue(SpinWait.SpinUntil(Function() mHosts.ClippedOutputs.Count = 1, 3000), "Not listed.")
        Assert.AreSame(mStorage.Physical(0), mHosts.ClippedOutputs(0).Output)
        Assert.AreEqual(0, mHosts.ClippedOutputs(0).ItemNames.Count)

        mStorage.Physical(0).LevelMeter.AddClipped(5)
        mStorage.Physical(1).LevelMeter.AddClipped(5)

        Assert.IsTrue(SpinWait.SpinUntil(Function() mHosts.ClippedOutputs.Count = 2, 3000), "The second is not listed.")

        Thread.Sleep(700)

        Assert.AreEqual(2, mHosts.ClippedOutputs.Count)
        Assert.AreSame(mStorage.Physical(1), mHosts.ClippedOutputs(1).Output)

        Dim before = Volatile.Read(changes)
        mHosts.IsShowRunning = False

        Assert.AreEqual(0, mHosts.ClippedOutputs.Count)
        Assert.AreEqual(before + 1, Volatile.Read(changes))
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ClearClipping_EmptiesAndListsAgain()
        CreateDevice()
        mHosts.IsShowRunning = True
        Dim changes = 0

        AddHandler mHosts.PropertyChanged,
            Sub(s, a)
                If a.PropertyName = NameOf(OutputDeviceHosts.ClippedOutputs) Then
                    Interlocked.Increment(changes)
                End If
            End Sub

        mStorage.Physical(0).LevelMeter.AddClipped(5)

        Assert.IsTrue(SpinWait.SpinUntil(Function() mHosts.ClippedOutputs.Count = 1, 3000), "Not listed.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() CountClippingMessages() = 1, 3000), "No message.")

        Dim before = Volatile.Read(changes)
        mHosts.ClearClipping()

        Assert.AreEqual(0, mHosts.ClippedOutputs.Count)
        Assert.AreEqual(0L, mStorage.Physical(0).LevelMeter.ClippedSamples)
        Assert.IsFalse(mStorage.Physical(0).LevelMeter.IsClipped)
        Assert.AreEqual(before + 1, Volatile.Read(changes))

        mStorage.Physical(0).LevelMeter.AddClipped(5)

        Assert.IsTrue(SpinWait.SpinUntil(Function() mHosts.ClippedOutputs.Count = 1, 3000), "Not listed again.")
        Assert.IsTrue(SpinWait.SpinUntil(Function() CountClippingMessages() = 2, 3000), "No second message.")
        Assert.AreSame(mStorage.Physical(0), mHosts.ClippedOutputs(0).Output)
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHosts_ClearClipping_NoneListed_NoChange()
        CreateDevice()
        mHosts.IsShowRunning = True
        Dim changes = 0

        AddHandler mHosts.PropertyChanged,
            Sub(s, a)
                If a.PropertyName = NameOf(OutputDeviceHosts.ClippedOutputs) Then
                    Interlocked.Increment(changes)
                End If
            End Sub

        mHosts.ClearClipping()

        Assert.AreEqual(0, Volatile.Read(changes))
        Assert.AreEqual(0, mHosts.ClippedOutputs.Count)
    End Sub


    <TestMethod>
    Public Sub AudioPhysicalChannel_HostedTestTone_FollowsVolumeAndCloses()
        Dim outputs = CreateDevice()

        mStorage.Physical(0).PlayTestSound()

        Assert.IsTrue(SpinWait.SpinUntil(Function() CountInputs(outputs(0)) = 1, 5000), "The tone does not join the mix.")

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        Dim p1 = PeakOfChannel1(ReadDevice(outputs(0), 4410), 2)
        mStorage.Physical(0).Volume = 0.5F
        ReadDevice(outputs(0), 4410)
        Dim p2 = PeakOfChannel1(ReadDevice(outputs(0), 4410), 2)

        Assert.AreEqual(0.5F, p2 / p1, 0.02F)

        Dim device = outputs(0).Players.Single()
        mStorage.Physical(0).StopTestSound()

        ReadUntil(outputs(0), Function(s) CountInputs(outputs(0)) = 0)

        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "The device stays open.")
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_ResetRequested_ReopensWithSameMix()
        Dim outputs = CreateDevice()
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        Dim host = mHosts.Acquire(mStorage.Physical(0))
        Dim mixer = host.Mixer
        Dim first = outputs(0).Players.Single()

        host.RequestReset()

        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = 2, 5000), "The device was not opened again.")

        Dim second = outputs(0).Players(1)
        Assert.IsTrue(first.IsDisposed)
        Assert.IsTrue(first.IsStopped)
        Assert.AreEqual(1, second.InitCount)
        Assert.IsTrue(second.IsPlaying)
        Assert.AreSame(mixer, second.Provider)
        Assert.IsFalse(events.Ended.WaitOne(200), "The file ended.")

        Dim isSounding = False

        For reads = 1 To 5
            isSounding = isSounding OrElse LastFrame(ReadDevice(second, 441), 1) <> 0F
        Next

        Assert.IsTrue(isSounding, "Nothing sounds after the reset.")
        Assert.AreEqual(0, mLog.AudioErrors.Count)

        mHosts.Release(host)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_ResetsRepeat_FailsAndEndsFiles()
        Dim outputs = CreateDevice()
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        Dim host = mHosts.Acquire(mStorage.Physical(0))

        For attempt = 1 To 3
            Dim expected = outputs(0).Players.Count + 1
            host.RequestReset()

            Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = expected, 5000), "No new device.")
        Next

        host.RequestReset()

        Assert.IsTrue(events.Ended.WaitOne(5000), "The file did not end.")
        StringAssert.Contains(events.EndError, "keeps asking to be reset")
        Assert.IsTrue(SpinWait.SpinUntil(Function() CountResetMessages() >= 1, 5000), "No message.")
        Assert.AreEqual(1, CountResetMessages())

        Dim last = outputs(0).Players(outputs(0).Players.Count - 1)
        Assert.IsTrue(SpinWait.SpinUntil(Function() last.IsDisposed, 5000), "The device stays open.")

        mHosts.Release(host)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_ResetAtNewRate_NewMixFilesEnd()
        Dim outputs = CreateDevice()
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        Dim host = mHosts.Acquire(mStorage.Physical(0))
        Dim oldMixer = host.Mixer
        outputs(0).HostSampleRate = 48000

        host.RequestReset()

        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = 2, 5000), "The device was not opened again.")
        Assert.IsTrue(events.Ended.WaitOne(5000), "The file did not end.")
        StringAssert.Contains(events.EndError, "48000 Hz")
        Assert.IsTrue(host.IsOpen)
        Assert.AreNotSame(oldMixer, host.Mixer)
        Assert.AreEqual(48000, host.WaveFormat.SampleRate)
        Assert.AreSame(host.Mixer, outputs(0).Players(1).Provider)
        Assert.IsTrue(outputs(0).Players(1).IsPlaying)
        Assert.IsTrue(
            SpinWait.SpinUntil(Function() outputs(0).DeviceSampleRate = 48000 AndAlso outputs(1).DeviceSampleRate = 48000, 5000),
            "The outputs do not know the new rate.")
        Assert.AreEqual(0, mLog.AudioErrors.Where(Function(m) m.Contains("stopped")).Count())

        Dim events2 As PlayerEvents = Nothing
        Dim pl2 = OpenAndPlay(events2)
        Dim isSounding = False

        For reads = 1 To 50
            isSounding = LastFrame(ReadDevice(outputs(0).Players(1), 441), 1) <> 0F
            If isSounding Then Exit For

            Thread.Sleep(1)
        Next

        Assert.IsTrue(isSounding, "Nothing sounds on the new mix.")

        mHosts.Release(host)
        pl.Dispose()
        pl2.Dispose()
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_ExclusiveDriverRateChanged_ReopenedWithoutReset()
        Dim outputs = CreateDevice()
        outputs(0).IsExclusive = True
        outputs(1).IsExclusive = True
        Dim events As PlayerEvents = Nothing
        Dim pl = OpenAndPlay(events)

        ReadUntil(outputs(0), Function(s) LastFrame(s, 1) <> 0F)

        outputs(0).HostSampleRate = 48000

        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = 2, 5000), "The device was not opened again.")
        Assert.IsTrue(events.Ended.WaitOne(5000), "The file did not end.")
        StringAssert.Contains(events.EndError, "48000 Hz")
        Assert.AreEqual(48000, outputs(0).Players(1).Provider.WaveFormat.SampleRate)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub OutputDeviceHost_ResetDuringControlPanel_ReopenedAfterIt()
        Dim outputs = CreateDevice()
        outputs(0).IsExclusive = True
        outputs(1).IsExclusive = True
        mHosts.IsShowRunning = True

        Assert.IsTrue(
            SpinWait.SpinUntil(Function() outputs(0).Players.Count = 1 AndAlso outputs(0).Players(0).IsPlaying, 5000),
            "The device does not play.")

        Dim host = mHosts.Acquire(mStorage.Physical(0))
        Dim playersInPanel = -1

        outputs(0).ControlPanelAction =
            Sub()
                host.RequestReset()
                PumpPending()
                playersInPanel = outputs(0).Players.Count
            End Sub

        Assert.IsTrue(mHosts.ShowControlPanel(outputs(0)))
        Assert.IsTrue(SpinWait.SpinUntil(Function() outputs(0).Players.Count = 2, 5000), "The device was not opened again.")
        Assert.AreEqual(1, playersInPanel)
        Assert.IsTrue(host.IsOpen)

        mHosts.Release(host)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Run the work queued on this thread, as the message loop of a modal dialog would.
    ''' </summary>
    Private Shared Sub PumpPending()
        Dim frame As New DispatcherFrame()
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, New Action(Sub() frame.Continue = False))
        Dispatcher.PushFrame(frame)
    End Sub


    Private Function CountStoppedMessages() As Integer
        SyncLock mLog.AudioErrors
            Return mLog.AudioErrors.Where(Function(m) m.Contains("stopped: Unplugged")).Count()
        End SyncLock
    End Function


    Private Function CountResetMessages() As Integer
        SyncLock mLog.AudioErrors
            Return mLog.AudioErrors.Where(Function(m) m.Contains("keeps asking to be reset")).Count()
        End SyncLock
    End Function


    Private Function CountClippingMessages() As Integer
        SyncLock mLog.AudioErrors
            Return mLog.AudioErrors.Where(Function(m) m.Contains("is clipping")).Count()
        End SyncLock
    End Function

#End Region

End Class

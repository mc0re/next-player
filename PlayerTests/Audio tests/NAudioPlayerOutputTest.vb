Imports System.IO
Imports System.Reflection
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer


<TestClass>
<TestCategory("NAudio player")>
Public Class NAudioPlayerOutputTest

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

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <ClassCleanup>
    Public Shared Sub CleanupClass()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub


    <TestInitialize>
    Public Sub InitTest()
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
        TruePeakCache.Default = New TruePeakCache()
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' An environment with one link per given output, and a mono file of 1000 samples.
    ''' </summary>
    Private Shared Function CreateStorage(ParamArray outputs As AudioOutputInterfaceBase()) As TestAudioEnvironmentStorage
        Dim storage As New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            storage.Physical(idx).AudioInterface = outputs(idx)
        Next

        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(storage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 1000"))

        Return storage
    End Function


    ''' <summary>
    ''' The number of handlers of the PropertyChanged event of the given object.
    ''' </summary>
    Private Shared Function CountHandlers(obj As PropertyChangedHelper) As Integer
        Dim field = GetType(PropertyChangedHelper).GetField(
            "PropertyChangedEvent", BindingFlags.Instance Or BindingFlags.NonPublic)
        Dim handlers = CType(field.GetValue(obj), [Delegate])

        Return If(handlers Is Nothing, 0, handlers.GetInvocationList().Length)
    End Function


    ''' <summary>
    ''' Mono 16 bit samples at 44.1 kHz, as the speech synthesizer produces them.
    ''' </summary>
    Private Shared Function CreateVoiceStream() As Stream
        Return New MemoryStream(New Byte(1999) {})
    End Function


    ''' <summary>
    ''' What the device would get: one read of the given number of frames from the provider of the output's player.
    ''' </summary>
    Private Shared Function ReadDevice(output As TestFailingOutputInterface, frames As Integer) As Single()
        Dim provider = output.Players.Last().Provider
        Dim bytes = New Byte(frames * provider.WaveFormat.BlockAlign - 1) {}
        Dim count = provider.Read(bytes, 0, bytes.Length)
        Dim samples = New Single(count \ 4 - 1) {}

        For idx = 0 To samples.Length - 1
            samples(idx) = BitConverter.ToSingle(bytes, idx * 4)
        Next

        Return samples
    End Function


    ''' <summary>
    ''' The mixer of the latest device player of the output; Nothing before it exists.
    ''' </summary>
    Private Shared Function GetMixer(output As TestFailingOutputInterface) As DeviceMixer
        Dim list As List(Of TestFailingWavePlayer)

        SyncLock output.Players
            list = output.Players.ToList()
        End SyncLock

        Return TryCast(list.LastOrDefault()?.Provider, DeviceMixer)
    End Function


    ''' <summary>
    ''' True when an input of the output's device mixer has started.
    ''' </summary>
    Private Shared Function IsInputStarted(output As TestFailingOutputInterface) As Boolean
        Dim mixer = GetMixer(output)

        Return mixer IsNot Nothing AndAlso mixer.Inputs.Any(Function(i) i.IsStarted)
    End Function


    ''' <summary>
    ''' A player of a longer file, playing on the given output; one read of the device has been made.
    ''' </summary>
    Private Shared Function CreateSoundingPlayer(output As TestFailingOutputInterface) As NAudioPlayer
        CreateStorage(output)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 200000"))
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()
        Assert.IsTrue(SpinWait.SpinUntil(Function() ReadDevice(output, 4410).Any(Function(s) s > 0.1F), 5000), "Nothing sounds.")

        Return pl
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub NAudioPlayer_PlayThrows_OpenFailsWithMessage()
        Dim output As New TestFailingOutputInterface With {.ThrowOnPlay = True}
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)

        Assert.IsFalse(events.WaitOpen(), "Opened without an output.")
        StringAssert.Contains(events.Reason, "has no physical channel")
        StringAssert.Contains(mLog.AudioErrors.Single(), "Device error in Play")

        Dim ran = False
        pl.Execute(Sub() ran = True)
        Assert.IsTrue(ran, "The player thread does not run any more.")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ExecuteThrows_CountedAsUnexpected()
        Dim errors As New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(errors)
        CreateStorage(New TestFailingOutputInterface())
        Dim pl As New NAudioPlayer()

        pl.Execute(Sub() Throw New InvalidOperationException("Test failure."))

        Assert.AreEqual(NameOf(NAudioPlayer), errors.Reports.Single().Source)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ExecuteWhileClosing_DroppedQuietly()
        Dim errors As New TestUnexpectedErrorReport()
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(errors)
        CreateStorage(New TestFailingOutputInterface())
        Dim pl As New NAudioPlayer()
        Dim ran = False
        Dim caller As Thread = Nothing

        pl.Execute(Sub()
                       caller = New Thread(Sub() pl.Execute(Sub() ran = True)) With {.IsBackground = True}
                       caller.Start()
                       ' The caller's operation waits behind this one
                       Thread.Sleep(100)
                       ' Nothing sounds: the player closes at once and its thread shuts down
                       pl.Dispose()
                   End Sub)

        Assert.IsTrue(caller.Join(5000), "Execute did not return.")
        Assert.IsFalse(ran)
        Assert.AreEqual(0, errors.Reports.Count)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PlayThrowsOnOneOutput_OtherPlays()
        Dim failing As New TestFailingOutputInterface With {.ThrowOnPlay = True}
        Dim working As New TestFailingOutputInterface()
        CreateStorage(failing, working)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()

        Assert.IsTrue(SpinWait.SpinUntil(Function() IsInputStarted(working), 5000), "The other output does not play.")
        Assert.IsTrue(working.Players.Single().IsPlaying)
        Assert.IsTrue(SpinWait.SpinUntil(Function() mLog.AudioErrors.Count > 0, 5000), "No message.")
        StringAssert.Contains(mLog.AudioErrors.Single(), "Device error in Play")
        ' Tried by the show start and by the sound itself
        Assert.IsTrue(
            SpinWait.SpinUntil(Function() failing.Players.ToList().All(Function(p) p.IsDisposed), 5000),
            "The failing device stays open.")
        Assert.IsFalse(events.Ended.WaitOne(200), "The file ended while an output plays.")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_DeviceStopThrows_AllReleased()
        Dim failing As New TestFailingOutputInterface With {.ThrowOnStop = True}
        Dim working As New TestFailingOutputInterface()
        CreateStorage(failing, working)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()
        Assert.IsTrue(SpinWait.SpinUntil(Function() IsInputStarted(working), 5000), "The other output does not play.")

        Dim caller As New Thread(Sub() pl.Dispose()) With {.IsBackground = True}
        caller.Start()

        Assert.IsTrue(caller.Join(5000), "Dispose did not return.")

        ' The window reports that no show runs: the devices opened for the sound are released
        mHosts.IsShowRunning = False

        Assert.IsTrue(SpinWait.SpinUntil(
            Function() working.Players.Single().IsDisposed AndAlso failing.Players.Single().IsDisposed, 8000), "Not released.")
        Assert.IsTrue(working.Players.Single().IsStopped, "The other output still plays.")
        Assert.AreEqual(0, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_NoOutput_Fails()
        CreateStorage(
            New TestFailingOutputInterface With {.IsUnavailable = True},
            New TestFailingOutputInterface With {.IsUnavailable = True})
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)

        Assert.IsFalse(events.WaitOpen(), "Opened without an output.")
        StringAssert.Contains(events.Reason, "Logical channel 1 has no physical channel")
        Assert.AreEqual(2, mLog.AudioErrors.Count)
        StringAssert.Contains(mLog.AudioErrors(0), "is not available")

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenAgain_OneDeviceInit()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        For openIdx = 1 To 3
            pl.Open("Any name.wav", 1)
            Assert.IsTrue(events.WaitOpen(), $"Open #{openIdx}: {events.Reason}")
            pl.Close()
        Next

        pl.Dispose()
        mHosts.IsShowRunning = False

        Assert.IsTrue(SpinWait.SpinUntil(Function() output.Players.Single().IsDisposed, 5000), "The device stays open.")
        Assert.AreEqual(1, output.Players.Single().InitCount)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenForDuration_NoOutputOpened()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 0)

        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Assert.IsTrue(pl.NaturalDuration.HasTimeSpan)
        ' 1000 samples of 32 bit at 44.1 kHz; TimeSpan.FromSeconds rounds to milliseconds
        Assert.AreEqual(1000 / 44100.0, pl.NaturalDuration.TimeSpan.TotalSeconds, 0.001)
        Assert.AreEqual(0, output.Players.Count)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_VoiceTwice_DeviceOpenedAgain()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.PlayAndForget(CreateVoiceStream(), 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.PlayAndForget(CreateVoiceStream(), 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)

        Assert.AreEqual(2, output.Players.Count)
        Assert.IsTrue(output.Players.All(Function(p) p.InitCount = 1))
        Assert.IsTrue(SpinWait.SpinUntil(Function() output.Players(0).IsDisposed, 5000), "The first phrase was not stopped.")
        Assert.IsTrue(output.Players(1).IsPlaying)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_VoiceChannelZero_NothingPlayed()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.PlayAndForget(CreateVoiceStream(), 0)
        pl.PlayAndForget(CreateVoiceStream(), 1)

        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Assert.AreEqual(1, output.Players.Count)

        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_OpenPlayDispose_NoHandlersLeft()
        Dim storage As New TestAudioEnvironmentStorage("1;1")
        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(storage)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(2, "0.5,0.25 x 1000"))

        Dim linkBefore = CountHandlers(storage.Links(0))
        Dim physicalBefore = CountHandlers(storage.Physical(0))
        Dim storageBefore = CountHandlers(storage)

        For playIdx = 1 To 5
            Dim pl As New NAudioPlayer()
            Dim events As New PlayerEvents(pl)

            pl.Open("Any name.wav", storage.Logical(0).Channel)
            Assert.IsTrue(events.WaitOpen(), events.Reason)
            pl.Play()
            Assert.IsTrue(events.Ended.WaitOne(10000), "The file did not end.")
            pl.Dispose()
        Next

        Assert.AreEqual(linkBefore, CountHandlers(storage.Links(0)), "Handlers on the link")
        Assert.AreEqual(physicalBefore, CountHandlers(storage.Physical(0)), "Handlers on the output")
        Assert.AreEqual(storageBefore, CountHandlers(storage), "Handlers on the environment")
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PositionSetNotApplied_ReadBack()
        CreateStorage(New TestFailingOutputInterface())
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)
        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        Dim position As TimeSpan

        ' On the player thread the set cannot be applied before the read
        pl.Execute(Sub()
                       pl.Position = TimeSpan.FromMilliseconds(10)
                       position = pl.Position
                   End Sub)

        Assert.AreEqual(TimeSpan.FromMilliseconds(10), position)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_PositionSetBeforeOpened_PlaysThere()
        Dim output As New TestFailingOutputInterface()
        CreateStorage(output)
        Dim pl As New NAudioPlayer()

        pl.Open("Any name.wav", 1)
        pl.Position = TimeSpan.FromMilliseconds(10)
        pl.Play()

        Assert.IsTrue(SpinWait.SpinUntil(Function() IsInputStarted(output), 5000), "Not playing.")
        Assert.AreEqual(10, pl.Position.TotalMilliseconds, 0.1)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_Pause_DeviceKeepsRunning()
        Dim output As New TestFailingOutputInterface()
        Dim pl = CreateSoundingPlayer(output)

        pl.Pause()

        Assert.IsTrue(SpinWait.SpinUntil(Function() ReadDevice(output, 4410).All(Function(s) s = 0), 5000), "Not silent.")
        Assert.IsTrue(output.Players.Single().IsPlaying, "The device was paused or stopped.")

        pl.Play()

        Assert.IsTrue(SpinWait.SpinUntil(Function() ReadDevice(output, 4410).Any(Function(s) s > 0.4F), 5000), "No sound after Play.")
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_DisposeWhileSounding_StopsAfterFade()
        Dim output As New TestFailingOutputInterface()
        Dim pl = CreateSoundingPlayer(output)
        Dim device = output.Players.Single()
        Dim samples As New List(Of Single)()

        pl.Dispose()
        mHosts.IsShowRunning = False

        Assert.IsFalse(device.IsStopped, "Stopped before the fade was read.")
        Assert.IsTrue(SpinWait.SpinUntil(
            Function()
                samples.AddRange(ReadDevice(output, 4410))
                Return device.IsDisposed
            End Function, 5000), "Not closed.")

        Assert.IsTrue(device.IsStopped)
        Assert.IsTrue(device.IsDisposed)
        Assert.IsTrue(samples.Count > 0)

        For idx = 1 To samples.Count - 1
            Assert.IsTrue(Math.Abs(samples(idx) - samples(idx - 1)) <= 0.002F, $"Step at sample {idx}")
        Next

        Assert.AreEqual(0F, samples.Last())
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_DisposeDeviceNotReading_ClosedAfterTimeout()
        Dim output As New TestFailingOutputInterface()
        Dim pl = CreateSoundingPlayer(output)
        Dim device = output.Players.Single()

        pl.Dispose()
        mHosts.IsShowRunning = False

        Assert.IsTrue(SpinWait.SpinUntil(Function() device.IsDisposed, 5000), "Not closed.")
        Assert.IsTrue(device.IsStopped)
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_FileOnTwoDevices_OneReaderPerDevice()
        Dim outputA1 As New TestFailingOutputInterface With {.DeviceKey = "A", .Channels = 2}
        Dim outputA2 As New TestFailingOutputInterface With {.DeviceKey = "A", .Channels = 2}
        Dim outputB As New TestFailingOutputInterface With {.DeviceKey = "B", .Channels = 2}
        Dim storage = CreateStorage(outputA1, outputA2, outputB)
        storage.Physical(1).DeviceChannel = 2
        Dim streams As New TestInputStreamProvider(1, "0.1 x 44100; 0.4 x 44100")
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(streams)
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)
        pl.Play()
        Assert.IsTrue(SpinWait.SpinUntil(Function() IsInputStarted(outputA1) AndAlso IsInputStarted(outputB), 5000), "Not playing.")

        ' The duration probe and one reader per device
        Assert.AreEqual(3, streams.CreatedCount)
        Assert.AreEqual(2, GetMixer(outputA1).Inputs.Single().LinkCount)
        Assert.AreEqual(1, GetMixer(outputB).Inputs.Single().LinkCount)

        ReadDevice(outputA1, 4410)
        ReadDevice(outputB, 4410)
        Dim beforeA = ReadDevice(outputA1, 441)
        ReadDevice(outputB, 441)
        pl.Position = TimeSpan.FromSeconds(1)
        Assert.IsTrue(SpinWait.SpinUntil(
            Function() GetMixer(outputA1).Inputs.Single().PendingSeekTicks >= 0 AndAlso
                GetMixer(outputB).Inputs.Single().PendingSeekTicks >= 0, 5000), "The seek did not reach both devices.")

        Dim samplesA = ReadDevice(outputA1, 441)
        Dim samplesB = ReadDevice(outputB, 441)

        For frameIdx = 0 To 440
            Assert.AreEqual(samplesA(frameIdx * 2), samplesA(frameIdx * 2 + 1), $"Device A, frame {frameIdx}")
            Assert.AreEqual(samplesA(frameIdx * 2), samplesB(frameIdx * 2), $"Devices A and B, frame {frameIdx}")
        Next

        ' The second part of the file is four times as loud
        Assert.AreEqual(4 * beforeA(0), samplesA(0), 0.001, "Not at the second part.")
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ResampledFileMeasured_InputHasCeiling()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .Channels = 2, .HostSampleRate = 48000}
        CreateStorage(output)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "1 x 44100"))
        TruePeakCache.Default = New TruePeakCache()
        Assert.IsTrue(TruePeakCache.Default.Measure("Any name.wav", Date.Now))
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)

        Assert.IsTrue(GetMixer(output).Inputs.Single().VolumeCeiling < 1F)
        pl.Dispose()
    End Sub


    <TestMethod>
    Public Sub NAudioPlayer_ResampledFileNotMeasured_NoCeiling()
        Dim output As New TestFailingOutputInterface With {.DeviceKey = "A", .Channels = 2, .HostSampleRate = 48000}
        CreateStorage(output)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "1 x 44100"))
        TruePeakCache.Default = New TruePeakCache()
        Dim pl As New NAudioPlayer()
        Dim events As New PlayerEvents(pl)

        pl.Open("Any name.wav", 1)
        Assert.IsTrue(events.WaitOpen(), events.Reason)

        Assert.AreEqual(Single.PositiveInfinity, GetMixer(output).Inputs.Single().VolumeCeiling)
        pl.Dispose()
    End Sub

#End Region

End Class

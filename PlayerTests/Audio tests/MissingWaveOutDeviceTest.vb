Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports NextPlayer


<TestClass>
<TestCategory("Output mixer")>
Public Class MissingWaveOutDeviceTest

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

    Private Const MissingName As String = "No such device 7Q"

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
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' A Wave Out output on device number 1 whose saved device is not among the present ones.
    ''' </summary>
    Private Shared Function CreateMissingOutput() As WaveOutAudioInterface
        Dim output As New WaveOutAudioInterface With {.DeviceNumber = 1, .DeviceName = MissingName, .Channels = 2}
        Assert.IsNotNull(output.CheckDevice({"A", "B"}))

        Return output
    End Function


    ''' <summary>
    ''' An environment with one output per given interface, all linked to one logical channel.
    ''' </summary>
    Private Sub CreateEnvironment(ParamArray outputs As AudioOutputInterfaceBase())
        mStorage = New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            mStorage.Physical(idx).AudioInterface = outputs(idx)
            mStorage.Physical(idx).Description = $"Output {idx + 1}"
        Next

        InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(mStorage)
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
    ''' The messages in the message list that contain the text.
    ''' </summary>
    Private Function Messages(text As String) As List(Of String)
        Return mLog.AudioErrors.ToArray().Concat(mLog.Warnings.ToArray()).Where(Function(m) m.Contains(text)).ToList()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub WaveOutCheckDevice_NamedDeviceMissing_SilentOnce()
        Dim output As New WaveOutAudioInterface With {.DeviceNumber = 1, .DeviceName = MissingName, .Channels = 2}

        Dim first = output.CheckDevice({"A", "B"})
        Dim second = output.CheckDevice({"A", "B"})

        Assert.AreEqual($"device '{MissingName}' is not connected; it stays silent.", first)
        Assert.IsNull(second)
        Assert.IsTrue(output.IsDeviceMissing)
        Assert.AreEqual(1, output.DeviceNumber)
        Assert.AreEqual(MissingName, output.DeviceName)
        Assert.AreNotEqual("WaveOut 1", output.GetDeviceKey())
        Assert.IsNull(output.FindEndpointId())

        Using player = output.CreatePlayer()
            Assert.IsInstanceOfType(player, GetType(SilentWavePlayer))
        End Using
    End Sub


    <TestMethod>
    Public Sub WaveOutCheckDevice_DeviceBack_PlaysAgainAndWarnsAgain()
        Dim output = CreateMissingOutput()

        Dim back = output.CheckDevice({"A", MissingName})

        Assert.IsNull(back)
        Assert.IsFalse(output.IsDeviceMissing)
        Assert.AreEqual("WaveOut 1", output.GetDeviceKey())

        Using player = output.CreateDevicePlayer({"A", MissingName})
            Dim waveOut = TryCast(player, WaveOutEvent)

            Assert.IsNotNull(waveOut)
            Assert.AreEqual(1, waveOut.DeviceNumber)
        End Using

        Dim again = output.CheckDevice({"A", "B"})

        Assert.IsNotNull(again)
        Assert.IsTrue(output.IsDeviceMissing)
    End Sub


    <TestMethod>
    Public Sub WaveOutCreateDevicePlayer_OtherDeviceAtNumber_Nothing()
        Dim output As New WaveOutAudioInterface With {.DeviceNumber = 1, .DeviceName = MissingName}

        Assert.IsFalse(output.IsDeviceMissing)
        Assert.IsNull(output.CreateDevicePlayer({"A", "B"}))
    End Sub


    <TestMethod>
    Public Sub WaveOutCheckDevice_NoSavedName_PlaysOnNumber()
        Dim output As New WaveOutAudioInterface With {.DeviceNumber = 1}
        output.DeviceName = Nothing

        Assert.IsNull(output.CheckDevice({"A"}))
        Assert.IsFalse(output.IsDeviceMissing)
        Assert.AreEqual("WaveOut 1", output.GetDeviceKey())
        Assert.IsNull(output.CreateDevicePlayer({"A"}))

        Using player = output.CreateDevicePlayer({"A", "B"})
            Dim waveOut = TryCast(player, WaveOutEvent)

            Assert.IsNotNull(waveOut)
            Assert.AreEqual(1, waveOut.DeviceNumber)
        End Using
    End Sub


    <TestMethod>
    Public Sub AudioEnvironmentStorage_MissingWaveOutDevice_OneWarning()
        Dim storage As New TestAudioEnvironmentStorage("1")
        storage.Physical(0).AudioInterface = New WaveOutAudioInterface With {.DeviceNumber = 50, .DeviceName = MissingName}
        storage.Physical(0).Description = "Stage left"

        storage.CheckDevices()
        storage.CheckDevices()

        CollectionAssert.AreEqual(
            {$"Physical channel 'Stage left': device '{MissingName}' is not connected; it stays silent."},
            Messages(MissingName))
        CollectionAssert.AreEqual(
            {$"Physical channel 'Stage left': device '{MissingName}' is not connected; it stays silent."},
            mLog.Warnings.ToArray())
        Assert.AreEqual(0, mLog.AudioErrors.Count)
    End Sub


    <TestMethod>
    Public Sub MissingDevice_FileOnlyOnIt_PlaysSilentlyToItsEnd()
        Dim output = CreateMissingOutput()
        CreateEnvironment(output)
        UseFile("0.5 x 8820")

        Dim events As PlayerEvents = Nothing
        OpenAndPlay(events)

        Assert.IsTrue(events.Ended.WaitOne(5000), "The sound did not end.")
        Assert.AreEqual(0F, mStorage.Physical(0).LevelMeter.ReadAndReset().Peak)
        Assert.AreEqual(0, Messages("cannot be opened").Count)
    End Sub


    <TestMethod>
    Public Sub MissingDevice_OtherOutput_Plays()
        Dim other As New TestFailingOutputInterface With {.DeviceKey = "Other"}
        CreateEnvironment(CreateMissingOutput(), other)
        UseFile("0.5 x 200000")
        mHosts.IsShowRunning = True

        OpenAndPlay()
        WaitPlaying(other)

        Dim mixer = TryCast(GetPlayers(other)(0).Provider, DeviceMixer)
        Assert.IsNotNull(mixer)
        Assert.IsTrue(SpinWait.SpinUntil(Function() mixer.Inputs.Count = 1, 5000), "The sound did not reach the mixer.")

        Dim samples = ReadDevice(GetPlayers(other)(0), 441)
        Assert.IsTrue(samples.Max(Function(s) Math.Abs(s)) > 0)

        Thread.Sleep(300)

        Assert.AreEqual(0F, mStorage.Physical(0).LevelMeter.ReadAndReset().Peak)
        Assert.IsTrue(mStorage.Physical(1).LevelMeter.ReadAndReset().Peak > 0)
        Assert.AreEqual(0, Messages("cannot be opened").Count)
    End Sub


    <TestMethod>
    Public Sub MissingDevice_DeviceBack_SilentHostClosedByRefresh()
        Dim output = CreateMissingOutput()
        CreateEnvironment(output)
        mHosts.IsShowRunning = True

        Dim host = mHosts.Acquire(mStorage.Physical(0))
        Assert.IsTrue(host.IsSilent)
        mHosts.Release(host)

        Assert.IsNull(output.CheckDevice({"A", MissingName}))
        mHosts.Refresh(False)

        Assert.IsTrue(host.WaitClosed(5000), "The silent host was kept.")
        Assert.AreEqual("WaveOut 1", output.GetDeviceKey())
    End Sub


    <TestMethod>
    Public Sub SilentWavePlayer_Play_ReadsInTime()
        Dim provider As New TestCountingWaveProvider()

        Using player As New SilentWavePlayer()
            player.Init(provider)
            Dim watch = Stopwatch.StartNew()
            player.Play()
            Thread.Sleep(500)
            player.Stop()
            Dim elapsed = watch.ElapsedMilliseconds
            Dim readMs = provider.BytesRead * 1000 \ provider.WaveFormat.AverageBytesPerSecond

            Assert.IsTrue(readMs >= 300, $"Read {readMs} ms in {elapsed} ms.")
            Assert.IsTrue(
                readMs <= elapsed + SilentWavePlayer.LeadMilliseconds + SilentWavePlayer.ReadMilliseconds,
                $"Read {readMs} ms in {elapsed} ms.")
            Assert.AreEqual(PlaybackState.Stopped, player.PlaybackState)
        End Using
    End Sub


    <TestMethod>
    Public Sub SilentWavePlayer_Pause_NoReads()
        Dim provider As New TestCountingWaveProvider()

        Using player As New SilentWavePlayer()
            player.Init(provider)
            player.Play()
            Thread.Sleep(200)
            player.Pause()
            Thread.Sleep(50)
            Dim before = provider.BytesRead
            Thread.Sleep(300)

            Assert.AreEqual(before, provider.BytesRead)
            Assert.AreEqual(PlaybackState.Paused, player.PlaybackState)

            player.Stop()
        End Using
    End Sub


    <TestMethod>
    Public Sub SilentWavePlayer_ReadFails_StoppedWithError()
        Dim provider As New TestCountingWaveProvider With {.IsFailing = True}
        Dim stopped As New ManualResetEventSlim(False)
        Dim failure As Exception = Nothing

        Using player As New SilentWavePlayer()
            AddHandler player.PlaybackStopped,
                Sub(s, a)
                    failure = a.Exception
                    stopped.Set()
                End Sub
            player.Init(provider)
            player.Play()

            Assert.IsTrue(stopped.Wait(2000), "The player did not stop.")
            Assert.IsInstanceOfType(failure, GetType(InvalidOperationException))
            Assert.AreEqual(PlaybackState.Stopped, player.PlaybackState)
        End Using
    End Sub

#End Region

End Class

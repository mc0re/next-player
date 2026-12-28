Imports System.Configuration
Imports System.Reflection
Imports Common
Imports NAudio.Wave
Imports NextPlayer
Imports Serilog
Imports Serilog.Events
Imports Serilog.Sinks.InMemory


<TestClass>
<TestCategory("NAudio player")>
Public Class OutputKeepAwakeTest

#Region " Fields "

    Private mSink As InMemorySink


    Private mLogger As ILogger


    Private mStoppedCount As Integer

#End Region


#Region " Init and clean-up "

    <ClassInitialize>
    Public Shared Sub InitClass(ctx As TestContext)
        SetupTestIo()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
    End Sub


    <TestInitialize>
    Public Sub InitTest()
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
        mSink = New InMemorySink()
        mLogger = New LoggerConfiguration().WriteTo.Sink(mSink).CreateLogger()
        mStoppedCount = 0
    End Sub

#End Region


#Region " Test utility "

    ''' <summary>
    ''' An environment with one physical channel per given output.
    ''' </summary>
    Private Shared Function CreateStorage(ParamArray outputs As TestFailingOutputInterface()) As TestAudioEnvironmentStorage
        Dim storage As New TestAudioEnvironmentStorage(String.Join(";", Enumerable.Repeat("1", outputs.Length)))

        For idx = 0 To outputs.Length - 1
            storage.Physical(idx).AudioInterface = outputs(idx)
            storage.Physical(idx).Description = $"Output {idx + 1}"
        Next

        Return storage
    End Function


    Private Function Warnings() As List(Of LogEvent)
        Return mSink.LogEvents.Where(Function(e) e.Level = LogEventLevel.Warning).ToList()
    End Function


    Private Function CreateKeeper() As OutputKeepAwake
        Return New OutputKeepAwake(mLogger, Sub() mStoppedCount += 1)
    End Function


    Private Shared Function HeldPlayer(output As TestFailingOutputInterface) As TestFailingWavePlayer
        Return output.Players.Last()
    End Function

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub Update_Off_NothingOpened()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, False)

        Assert.AreEqual(0, first.Players.Count)
        Assert.AreEqual(0, second.Players.Count)
        Assert.AreEqual(0, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_On_OneStreamPerDevice()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)

        For Each output In {first, second}
            Dim player = output.Players.Single()
            Assert.AreEqual(1, player.InitCount)
            Assert.IsTrue(player.IsPlaying)
            Assert.IsFalse(player.IsDisposed)
        Next

        Assert.AreEqual(2, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_TwoChannelsOneDevice_OneStream()
        Dim first As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, first)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)

        Assert.AreEqual(1, first.Players.Count)
        Assert.AreEqual(1, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_ExclusiveOutput_NotOpenedLoggedOnce()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface() With {.IsExclusive = True}
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        keeper.Update(storage, True)

        Assert.AreEqual(0, second.Players.Count)
        Assert.AreEqual(1, first.Players.Count)

        Dim events = mSink.LogEvents.Where(
            Function(e) e.RenderMessage().Contains("Output 2") AndAlso e.RenderMessage().Contains("ASIO")).ToList()
        Assert.AreEqual(1, events.Count)
    End Sub


    <TestMethod>
    Public Sub Update_DisabledChannel_NotOpened()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()
        storage.Physical(1).IsEnabled = False

        keeper.Update(storage, True)

        Assert.AreEqual(1, first.Players.Count)
        Assert.AreEqual(0, second.Players.Count)
    End Sub


    <TestMethod>
    Public Sub Update_Again_StreamKept()
        Dim first As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        keeper.Update(storage, True)

        Assert.AreEqual(1, first.Players.Count)
        Assert.IsTrue(HeldPlayer(first).IsPlaying)
        Assert.IsFalse(HeldPlayer(first).IsDisposed)
    End Sub


    <TestMethod>
    Public Sub Update_Off_StreamsClosed()
        Dim first As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        keeper.Update(storage, False)

        Assert.IsTrue(HeldPlayer(first).IsStopped)
        Assert.IsTrue(HeldPlayer(first).IsDisposed)
        Assert.AreEqual(0, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_DeviceNoLongerUsed_StreamClosed()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim keeper = CreateKeeper()

        keeper.Update(CreateStorage(first, second), True)
        keeper.Update(CreateStorage(first), True)

        Assert.IsTrue(HeldPlayer(second).IsStopped)
        Assert.IsTrue(HeldPlayer(second).IsDisposed)
        Assert.IsTrue(HeldPlayer(first).IsPlaying)
        Assert.IsFalse(HeldPlayer(first).IsDisposed)
        Assert.AreEqual(1, first.Players.Count)
    End Sub


    <TestMethod>
    Public Sub Close_Held_StreamsClosed()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface()
        Dim keeper = CreateKeeper()

        keeper.Update(CreateStorage(first, second), True)
        keeper.Close()

        For Each output In {first, second}
            Assert.IsTrue(HeldPlayer(output).IsStopped)
            Assert.IsTrue(HeldPlayer(output).IsDisposed)
        Next

        Assert.AreEqual(0, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_UnavailableDevice_LoggedNotRetried()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface() With {.IsUnavailable = True}
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        keeper.Update(storage, True)
        keeper.Update(storage, True)

        Dim logged = Warnings()
        Assert.AreEqual(1, logged.Count)
        Assert.IsTrue(logged(0).RenderMessage().Contains("Output 2"))
        Assert.IsTrue(keeper.FailedDevices.Contains(second))
        Assert.IsTrue(keeper.Devices.Contains(first))
    End Sub


    <TestMethod>
    Public Sub Update_SwitchedOnAgain_FailedDeviceRetried()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface() With {.ThrowOnInit = True}
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        second.ThrowOnInit = False
        keeper.Update(storage, False)
        keeper.Update(storage, True)

        Assert.AreEqual(2, second.Players.Count)
        Assert.IsTrue(HeldPlayer(second).IsPlaying)
        Assert.AreEqual(0, keeper.FailedDevices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_Renewed_NewStreamBeforeOldClosed()
        Dim first As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        keeper.Update(storage, True, True)

        Assert.AreEqual(2, first.Players.Count)
        Assert.IsTrue(first.Players(0).IsStopped)
        Assert.IsTrue(first.Players(0).IsDisposed)
        Assert.IsTrue(first.Players(1).IsPlaying)
        Assert.IsFalse(first.Players(1).IsDisposed)
    End Sub


    <TestMethod>
    Public Sub Update_Renewed_FailedDeviceRetried()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface() With {.IsUnavailable = True}
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)
        second.IsUnavailable = False
        keeper.Update(storage, True, True)

        Assert.AreEqual(1, second.Players.Count)
        Assert.IsTrue(HeldPlayer(second).IsPlaying)
    End Sub


    <TestMethod>
    Public Sub Update_PlayThrows_LoggedAndReleased()
        Dim first As New TestFailingOutputInterface()
        Dim second As New TestFailingOutputInterface() With {.ThrowOnPlay = True}
        Dim storage = CreateStorage(first, second)
        Dim keeper = CreateKeeper()

        keeper.Update(storage, True)

        Assert.IsTrue(HeldPlayer(second).IsDisposed)

        Dim logged = Warnings()
        Assert.AreEqual(1, logged.Count)
        Assert.IsTrue(logged(0).RenderMessage().Contains("Output 2"))
        Assert.AreEqual(1, keeper.Devices.Count())
    End Sub


    <TestMethod>
    Public Sub Update_StreamFails_ClosedLoggedNotReopened()
        Dim first As New TestFailingOutputInterface()
        Dim storage = CreateStorage(first)
        Dim keeper = CreateKeeper()
        Dim failure As New InvalidOperationException("Device unplugged.")

        keeper.Update(storage, True)
        HeldPlayer(first).Fail(failure)

        Assert.AreEqual(1, mStoppedCount)

        keeper.Update(storage, True)

        Assert.IsTrue(HeldPlayer(first).IsDisposed)
        Assert.AreEqual(1, first.Players.Count)

        Dim logged = Warnings()
        Assert.AreEqual(1, logged.Count)
        Assert.IsTrue(logged(0).RenderMessage().Contains("Output 1"))
        Assert.AreSame(failure, logged(0).Exception)
        Assert.IsTrue(keeper.FailedDevices.Contains(first))

        keeper.Update(storage, True)

        Assert.AreEqual(1, first.Players.Count)
    End Sub


    <TestMethod>
    Public Sub Update_Held_DeliversSilence()
        Dim first As New TestFailingOutputInterface()
        Dim keeper = CreateKeeper()
        keeper.Update(CreateStorage(first), True)

        Dim buffer(4095) As Byte
        For idx = 0 To buffer.Length - 1
            buffer(idx) = 255
        Next

        Dim provider = HeldPlayer(first).Provider
        Dim read = provider.Read(buffer, 0, buffer.Length)

        Assert.AreEqual(buffer.Length, read)
        Assert.IsTrue(buffer.All(Function(b) b = 0))
        Assert.AreEqual(WaveFormatEncoding.IeeeFloat, provider.WaveFormat.Encoding)
        Assert.AreEqual(1, provider.WaveFormat.Channels)
    End Sub


    <TestMethod>
    Public Sub KeepOutputsAwakeSetting_Default_Off()
        Dim pi = GetType(AppConfiguration).Assembly.GetType("NextPlayer.MySettings").GetProperty("KeepOutputsAwake")

        Assert.IsNotNull(pi.GetCustomAttribute(Of UserScopedSettingAttribute)())
        Assert.AreEqual(GetType(Boolean), pi.PropertyType)
        Assert.AreEqual("False", pi.GetCustomAttribute(Of DefaultSettingValueAttribute)().Value)
    End Sub

#End Region

End Class

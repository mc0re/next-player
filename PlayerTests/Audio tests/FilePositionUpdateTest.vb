Imports System.IO
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' What a file's position update returns: the clock of the playback follows it.
''' </summary>
<TestClass>
<TestCategory("Audio library")>
Public Class FilePositionUpdateTest

#Region " Fields "

    Private mPlayer As TestAudioPlayer


    Private mTempFile As String

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())
        InterfaceMapper.SetInstance(Of ILogger)(New LoggerConfiguration().CreateLogger())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())

        Dim timeService As New TestTimeService()
        InterfaceMapper.SetInstance(Of ITimeService)(timeService)
        TestTimeService.CurrentTime = timeService.GetTime(2019, 10, 5, 12, 0, 0)

        mPlayer = New TestAudioPlayer()
        InterfaceMapper.SetInstance(Of IAudioPlayer)(mPlayer)
        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(New TestAudioChannelStorage())
        mTempFile = Path.GetTempFileName()
    End Sub


    <TestCleanup>
    Public Sub CleanUp()
        IO.File.Delete(mTempFile)
    End Sub

#End Region


#Region " UpdatePlayPosition "

    <TestMethod>
    Public Sub UpdatePlayPosition_NoPlayer_Nothing()
        Dim file = CreateFile(True)

        Assert.IsFalse(file.UpdatePlayPosition().HasValue)
    End Sub


    <TestMethod>
    Public Sub UpdatePlayPosition_StartPending_StartPosition()
        Dim file = CreateFile(True)
        file.PrepareStartAt(TimeSpan.FromSeconds(5))

        Assert.AreEqual(TimeSpan.FromSeconds(5), file.UpdatePlayPosition())
    End Sub


    <TestMethod>
    Public Sub UpdatePlayPosition_Opening_StartPosition()
        mPlayer.IsOpenDeferred = True
        Dim file = CreateFile(True)
        file.PrepareStartAt(TimeSpan.FromSeconds(5))
        file.Start()

        Assert.AreEqual(TimeSpan.FromSeconds(5), file.UpdatePlayPosition())
    End Sub


    <TestMethod>
    Public Sub UpdatePlayPosition_Playing_PlayerPosition()
        Dim file = CreateFile(True)
        file.PrepareStart()
        file.Start()
        mPlayer.Position = TimeSpan.FromSeconds(12)

        Dim position = file.UpdatePlayPosition()

        Assert.AreEqual(TimeSpan.FromSeconds(12), position)
        Assert.AreEqual(TimeSpan.FromSeconds(12), file.PlayPosition)
    End Sub


    <TestMethod>
    Public Sub UpdatePlayPosition_AtCutOff_PositionAndEnded()
        Dim file = CreateFile(True)
        file.StopPosition = TimeSpan.FromSeconds(10)
        Dim ends = 0
        AddHandler file.EndReached, Sub(s) ends += 1
        file.PrepareStart()
        file.Start()
        mPlayer.Position = TimeSpan.FromSeconds(55)

        Dim position = file.UpdatePlayPosition()

        Assert.AreEqual(TimeSpan.FromSeconds(55), position)
        Assert.AreEqual(1, ends)
        Assert.IsFalse(file.IsPlaying)
    End Sub


    <TestMethod>
    Public Sub UpdatePlayPosition_PlayerChangedMeanwhile_Nothing()
        Dim file = CreateFile(True)
        file.PrepareStart()
        file.Start()
        mPlayer.Position = TimeSpan.FromSeconds(12)
        mPlayer.ExecuteHook = Sub() file.Stop(False)

        Dim position = file.UpdatePlayPosition()

        Assert.IsFalse(position.HasValue)
        Assert.IsFalse(file.IsPlaying)
    End Sub

#End Region


#Region " Utility "

    Private Function CreateFile(hasFile As Boolean) As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Rain", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60),
            .AbsFileToPlay = If(hasFile, mTempFile, Path.Combine(Path.GetTempPath(), "no-such-folder", "rain.wav"))
        }
    End Function

#End Region

End Class

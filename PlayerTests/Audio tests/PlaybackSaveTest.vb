Imports System.IO
Imports System.Text
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog


''' <summary>
''' Playback alone never marks the playlist modified.
''' </summary>
<TestClass>
<TestCategory("Playlist handling")>
Public Class PlaybackSaveTest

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


    <TestMethod>
    Public Sub File_StartOtherDuration_DurationTakenNotMarked()
        Dim file = CreateFile()
        Dim list = CreateSavedList(file)

        StartFile(file)

        Assert.AreEqual(TimeSpan.FromSeconds(60), file.Duration)
        Assert.IsFalse(file.IsSaveNeeded)
        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub File_StartOtherDurationLengthStop_StopFollowsNotMarked()
        Dim file = CreateFile()
        file.StopKind = StopPositionKinds.Length
        file.StopValue = TimeSpan.FromMilliseconds(33175)
        Dim list = CreateSavedList(file)

        StartFile(file)

        Assert.AreEqual(TimeSpan.FromMilliseconds(60000 - 33175), file.StopPosition)
        Assert.IsFalse(file.IsSaveNeeded)
        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub File_StartOtherDurationThenEdit_PlayerDurationSaved()
        Dim file = CreateFile()
        Dim list = CreateSavedList(file)
        StartFile(file)

        file.Volume = 0.5F

        Assert.IsTrue(list.IsSaveNeeded)
        StringAssert.Contains(Serialize(list), "<Duration>60000</Duration>")
    End Sub


    <TestMethod>
    Public Sub File_DurationEdited_Marked()
        Dim file = CreateFile()
        Dim list = CreateSavedList(file)

        file.Duration = TimeSpan.FromSeconds(61)

        Assert.IsTrue(file.IsSaveNeeded)
        Assert.IsTrue(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub Presentation_LoadingFailedChanged_NotMarked()
        Dim list = CreateSavedList(CreateFile())

        list.PresentationFile.IsLoadingFailed = True

        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub Presentation_FileNameChanged_Marked()
        Dim list = CreateSavedList(CreateFile())

        list.PresentationFile.FileName = "Show.pptx"

        Assert.IsTrue(list.IsSaveNeeded)
    End Sub


#Region " Utility "

    ''' <summary>
    ''' A file with a player, whose saved duration is a frame longer than the player reads.
    ''' </summary>
    Private Function CreateFile() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Rain",
            .HasDuration = True,
            .Duration = TimeSpan.FromMilliseconds(60026),
            .AbsFileToPlay = mTempFile
        }
    End Function


    ''' <summary>
    ''' A list with the file, saved: nothing is left to save.
    ''' </summary>
    Private Shared Function CreateSavedList(file As PlayerActionFile) As PlayerActionCollection
        Dim list As New PlayerActionCollection()
        list.Items.Add(file)

        Using strm As New MemoryStream()
            list.Save(strm, Path.Combine(Path.GetTempPath(), "playback-save.tpl"))
        End Using

        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(New TestAudioChannelStorage())
        Assert.IsFalse(list.IsSaveNeeded)
        Return list
    End Function


    Private Shared Sub StartFile(file As PlayerActionFile)
        file.PrepareStart()
        file.Start()
    End Sub


    Private Shared Function Serialize(list As PlayerActionCollection) As String
        Using strm As New MemoryStream()
            list.Save(strm)
            Return Encoding.UTF8.GetString(strm.ToArray())
        End Using
    End Function

#End Region

End Class

Imports System.IO
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer
Imports PlayerActions


<TestClass>
<TestCategory("Audio output")>
Public Class AudioFileFormatTest

#Region " Fields "

    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub FileCache_ReadFormatWave_RateAndChannels()
        Dim format = FileCache.Instance.ReadFormat(GetTestFilePath("Wave sample.wav"))

        Assert.IsNotNull(format)
        Assert.AreEqual(22000, format.SampleRate)
        Assert.AreEqual(1, format.Channels)
    End Sub


    <TestMethod>
    Public Sub FileCache_ReadFormatMp3_RateAndChannels()
        Dim format = FileCache.Instance.ReadFormat(GetTestFilePath("Electronic [Nokia].mp3"))

        Assert.IsNotNull(format)
        Assert.AreEqual(22050, format.SampleRate)
        Assert.AreEqual(1, format.Channels)
    End Sub


    <TestMethod>
    Public Sub FileCache_ReadFormatMissingFile_Nothing()
        Dim missing = Path.Combine(Path.GetTempPath(), "no-such-folder", "rain.wav")

        Assert.IsNull(FileCache.Instance.ReadFormat(missing))
    End Sub


    <TestMethod>
    Public Sub FileCache_ReadFormatNotAudio_Nothing()
        Assert.IsNull(FileCache.Instance.ReadFormat(GetTestFilePath("WrongMp3.mp3")))
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_AfterLoad_FormatReadNotSaved()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(
            New TestInputStreamProvider(2, "0.5,0.5 x 100") With {.SampleRate = 48000, .ReadFormatDelayMilliseconds = 200})
        Dim action = CreateAction()

        action.AfterLoad(String.Empty)
        action.IsSaveNeeded = False

        Assert.IsTrue(
            SpinWait.SpinUntil(Function() action.FileSampleRate = 48000 AndAlso action.FileChannelCount = 2, 5000),
            "The format was not read.")
        Assert.IsFalse(action.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_FileUnreadable_FormatZero()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider() With {.ReadFormatDelayMilliseconds = 0})
        Dim action = CreateAction()

        action.AfterLoad(String.Empty)
        Thread.Sleep(300)

        Assert.AreEqual(0, action.FileSampleRate)
        Assert.AreEqual(0, action.FileChannelCount)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' A file action whose timestamp and duration are known, so loading it asks for no duration.
    ''' </summary>
    Private Shared Function CreateAction() As PlayerActionFile
        Dim file = GetTestFilePath("Wave sample.wav")

        Return New PlayerActionFile(file) With {
            .FileTimestamp = IO.File.GetLastWriteTime(file),
            .Duration = TimeSpan.FromSeconds(1)
        }
    End Function

#End Region

End Class

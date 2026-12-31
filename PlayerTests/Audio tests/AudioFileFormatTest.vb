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


    Private mSavedPeaks As TruePeakCache

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        mSavedPeaks = TruePeakCache.Default
        TruePeakCache.Default = New TruePeakCache()
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
        TruePeakCache.Default = mSavedPeaks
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

        TruePeakCache.Default.Store(GetTestFilePath("Wave sample.wav"), action.FileTimestamp, 0.5F)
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


    <TestMethod>
    Public Sub PlayerActionFile_LoudFileMeasuredBefore_CeilingAtOnce()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "1 x 44100"))
        Dim path = GetTestFilePath("Wave sample.wav")
        Dim action = CreateAction()
        Dim peak As Single

        Assert.IsTrue(TruePeakCache.Default.Measure(path, action.FileTimestamp))

        action.AfterLoad(IO.Path.GetDirectoryName(path))

        Assert.IsTrue(TruePeakCache.Default.TryGetPeak(path, peak))
        Assert.IsTrue(action.ResampledVolumeCeiling.HasValue)
        Assert.AreEqual(1 / (peak * DeviceInput.ResampledPeakMargin), action.ResampledVolumeCeiling.Value, 0.000001F)
        Assert.IsTrue(action.ResampledVolumeCeiling.Value < 1)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_QuietFileMeasuredBefore_NoCeiling()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider(1, "0.5 x 44100"))
        Dim path = GetTestFilePath("Wave sample.wav")
        Dim action = CreateAction()
        Dim peak As Single

        Assert.IsTrue(TruePeakCache.Default.Measure(path, action.FileTimestamp))

        action.AfterLoad(IO.Path.GetDirectoryName(path))

        Assert.IsTrue(TruePeakCache.Default.TryGetPeak(path, peak))
        Assert.IsNull(action.ResampledVolumeCeiling)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_LoudFileMeasuredAfterLoad_PostedAndSaveNeeded()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(
            New TestInputStreamProvider(1, "1 x 44100") With {.ReadFormatDelayMilliseconds = 2000})
        Dim action = CreateAction()
        Dim context As New TestSynchronizationContext()
        Dim previous = SynchronizationContext.Current
        Dim raised As New List(Of String)()

        SynchronizationContext.SetSynchronizationContext(context)

        Try
            action.AfterLoad(String.Empty)
        Finally
            SynchronizationContext.SetSynchronizationContext(previous)
        End Try

        action.IsSaveNeeded = False

        Assert.IsNull(action.ResampledVolumeCeiling)
        Assert.IsTrue(SpinWait.SpinUntil(Function() context.Count = 1, 5000), "Nothing was posted.")
        Assert.IsNull(action.ResampledVolumeCeiling)
        Assert.IsFalse(action.IsSaveNeeded)

        AddHandler action.PropertyChanged, Sub(s, e) raised.Add(e.PropertyName)
        context.RunAll()

        Assert.IsTrue(action.ResampledVolumeCeiling.HasValue)
        Assert.IsTrue(action.TruePeak.HasValue)
        CollectionAssert.Contains(raised, NameOf(PlayerActionFile.ResampledVolumeCeiling))
        CollectionAssert.Contains(raised, NameOf(PlayerActionFile.TruePeak))
        Assert.IsTrue(action.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_FileUnreadable_NoCeiling()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())
        Dim action = CreateAction()

        action.AfterLoad(String.Empty)
        Thread.Sleep(300)

        Assert.IsNull(action.ResampledVolumeCeiling)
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

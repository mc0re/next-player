Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports Common
Imports NextPlayer
Imports PlayerActions
Imports TextChannelLibrary


''' <summary>
''' The true peak of a file saved in the playlist: the format of the file, what a load does with it, and what is measured
''' again when the file has changed.
''' </summary>
<TestClass>
<TestCategory("Output mixer")>
Public Class SavedTruePeakTest

#Region " Constants "

    Private Const SoundFolder = "C:\Sounds"


    Private Shared ReadOnly FileTime As New Date(2024, 2, 11, 13, 14, 42)


    Private Const SavedPeak As Single = 1.1561F

#End Region


#Region " Fields "

    Private mLog As TestMessageLog


    Private mSavedPeaks As TruePeakCache


    Private mSavedCheck As FileTimestampCheck


    Private mFileTime As Date


    Private mProvider As TestInputStreamProvider

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub InitTest()
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        mSavedPeaks = TruePeakCache.Default
        TruePeakCache.Default = New TruePeakCache()
        mSavedCheck = FileTimestampCheck.Default
        mFileTime = FileTime
        FileTimestampCheck.Default = New FileTimestampCheck(Function(p) mFileTime, TimeSpan.FromSeconds(5), Function(p) False)
        mProvider = New TestInputStreamProvider(1, "1 x 44100")
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(mProvider)
    End Sub


    <TestCleanup>
    Public Sub CleanupTest()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
        TruePeakCache.Default = mSavedPeaks
        FileTimestampCheck.Default = mSavedCheck
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    Public Sub PlayerActionFile_SerializeWithPeak_RoundTrip()
        Dim xml = Serialize(CreateAction(SavedPeak))

        StringAssert.Contains(xml, "<TruePeak>1.1561</TruePeak>")
        Assert.IsTrue(xml.IndexOf("</FileTimestamp>") < xml.IndexOf("<TruePeak>"), xml)

        Dim loaded = Deserialize(xml)

        Assert.AreEqual(Of Single?)(SavedPeak, loaded.TruePeak)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_SerializeWithoutPeak_NoElement()
        Dim xml = Serialize(CreateAction())

        Assert.IsFalse(xml.Contains("TruePeak"), xml)
        Assert.IsNull(Deserialize(xml).TruePeak)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_DeserializeOldXml_NotMeasured()
        Dim loaded = Deserialize(CreateOldXml(String.Empty))

        Assert.IsNull(loaded.TruePeak)
        Assert.AreEqual(FileTime, loaded.FileTimestamp)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_DeserializeUnknownElement_Ignored()
        Dim loaded = Deserialize(CreateOldXml("  <FuturePeak>0.5</FuturePeak>" & vbCrLf))

        Assert.AreEqual("Old", loaded.Name)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_AfterLoadValidPeak_NotMeasuredCeilingAtOnce()
        Dim action = CreateAction(SavedPeak)
        Dim peak As Single
        action.IsSaveNeeded = False

        action.AfterLoad(SoundFolder)

        Assert.IsTrue(TruePeakCache.Default.TryGetPeak("C:\Sounds\a.wav", peak))
        Assert.AreEqual(SavedPeak, peak)
        Assert.IsTrue(action.ResampledVolumeCeiling.HasValue)
        Assert.AreEqual(DeviceInput.GetResampledCeiling(SavedPeak), action.ResampledVolumeCeiling.Value, 0.000001F)

        WaitForMeasurements()

        Assert.AreEqual(0, mProvider.FileStreamCount)
        Assert.AreEqual(Of Single?)(SavedPeak, action.TruePeak)
        Assert.IsFalse(action.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_AfterLoadFileChanged_MeasuredAndReplaced()
        Dim action = CreateAction(0.25F)
        Dim peak As Single
        mFileTime = FileTime.AddMinutes(1)

        action.AfterLoad(SoundFolder)

        Assert.IsNull(action.TruePeak)
        Assert.AreEqual(mFileTime, action.FileTimestamp)
        action.IsSaveNeeded = False

        WaitForMeasurements()

        Assert.IsTrue(TruePeakCache.Default.TryGetPeak("C:\Sounds\a.wav", peak))
        Assert.AreEqual(Of Single?)(peak, action.TruePeak)
        Assert.AreNotEqual(0.25F, peak)
        Assert.IsTrue(action.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_AfterLoadFileMissing_PeakDropped()
        mFileTime = File.GetLastWriteTime(Path.GetRandomFileName())
        Dim action = CreateAction(SavedPeak)
        Dim peak As Single

        action.AfterLoad(SoundFolder)

        Assert.IsNull(action.TruePeak)
        Assert.IsNull(action.ResampledVolumeCeiling)
        Assert.IsFalse(TruePeakCache.Default.TryGetPeak("C:\Sounds\a.wav", peak))
    End Sub


    <TestMethod>
    Public Sub PlayerActionFile_ReplacedWithoutRoot_TimeSetAndMeasured()
        Dim action = CreateAction(SavedPeak)
        Dim peak As Single
        action.AfterLoad(SoundFolder)

        action.FileToPlay = "C:\Sounds\b.wav"
        action.FileTimestamp = Date.MinValue
        action.AfterLoad(String.Empty)

        Assert.AreEqual(FileTime, action.FileTimestamp)
        Assert.IsNull(action.TruePeak)

        WaitForMeasurements()

        Assert.IsTrue(TruePeakCache.Default.TryGetPeak("C:\Sounds\b.wav", peak))
        Assert.AreEqual(Of Single?)(peak, action.TruePeak)
    End Sub


    <TestMethod>
    Public Sub ActionCollection_SaveMeasuredAndNot_ElementOnlyForMeasured()
        Dim list As New PlayerActionCollection()
        list.Items.Add(New PlayerActionFile("C:\Sounds\a.wav") With {.TruePeak = SavedPeak})
        list.Items.Add(New PlayerActionFile("C:\Sounds\b.wav"))

        Using strm As New MemoryStream()
            list.Save(strm)
            Dim xml = Text.Encoding.UTF8.GetString(strm.ToArray())

            Assert.AreEqual(1, Regex.Matches(xml, "<TruePeak>").Count, xml)
            StringAssert.Contains(xml, "<TruePeak>1.1561</TruePeak>")
        End Using
    End Sub


    <TestMethod>
    Public Sub ActionCollection_LoadSavedPeak_CeilingKnownNotModified()
        SetupLoad()
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(New TestInputStreamProvider())
        Dim fileName = Path.Combine(Path.GetTempPath(), $"saved-peak-{Guid.NewGuid():N}.tpl")
        Dim peak As Single

        Try
            File.WriteAllText(fileName, CreatePlaylistXml())

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNotNull(loaded, String.Join("; ", mLog.FileErrors))

            Dim measured = CType(loaded.Items(0), PlayerActionFile)
            Dim old = CType(loaded.Items(1), PlayerActionFile)
            Assert.AreEqual(Of Single?)(SavedPeak, measured.TruePeak)
            Assert.IsTrue(measured.ResampledVolumeCeiling.HasValue)
            Assert.IsTrue(TruePeakCache.Default.TryGetPeak(measured.AbsFileToPlay, peak))
            Assert.AreEqual(SavedPeak, peak)
            Assert.IsNull(old.TruePeak)
            Assert.IsFalse(loaded.IsSaveNeeded)
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod>
    Public Sub ActionCollection_PeakWhileMeasuring_SaveLeftForTheEnd()
        Using gate As New ManualResetEventSlim(False)
            mProvider.FileStreamHook = Sub() gate.Wait(5000)
            TruePeakCache.Default = New TruePeakCache(2)
            Dim list As New PlayerActionCollection()
            Dim file = CreateAction()
            list.Items.Add(file)
            Dim changes As New List(Of PlayerNotifyCollectionChangedEventArgs)()
            AddHandler list.CollectionChanged, Sub(sender, args) changes.Add(CType(args, PlayerNotifyCollectionChangedEventArgs))

            TruePeakCache.Default.Request("C:\Sounds\other.wav", FileTime)
            file.TruePeak = 0.5F
            Dim whileMeasuring = PlayerActionCollection.IsMeasuredPeak(changes.Last())
            gate.Set()
            WaitForMeasurements()
            Dim afterwards = PlayerActionCollection.IsMeasuredPeak(changes.Last())
            file.Volume = 0.5F
            Dim volume = PlayerActionCollection.IsMeasuredPeak(changes.Last())

            Assert.IsTrue(whileMeasuring)
            Assert.IsFalse(afterwards)
            Assert.IsFalse(volume)
        End Using
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' A file action with a current timestamp and duration, so a load asks for no duration.
    ''' </summary>
    Private Shared Function CreateAction(Optional peak As Single? = Nothing) As PlayerActionFile
        Return New PlayerActionFile() With {
            .FileToPlay = "a.wav", .FileTimestamp = FileTime, .HasDuration = True, .Duration = TimeSpan.FromSeconds(1),
            .TruePeak = peak
        }
    End Function


    ''' <summary>
    ''' Wait until the measuring has ended and its callbacks have run.
    ''' </summary>
    Private Shared Sub WaitForMeasurements()
        Assert.IsTrue(SpinWait.SpinUntil(Function() Not TruePeakCache.Default.IsMeasuring, 5000), "The measuring did not end.")
    End Sub


    Private Shared Sub SetupLoad()
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New TestSpeechSynthesizer())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
        SetupTestIo()
    End Sub


    Private Shared Function Serialize(action As PlayerActionFile) As String
        Dim serializer As New XmlSerializer(GetType(PlayerActionFile))

        Using writer As New StringWriter()
            serializer.Serialize(writer, action)
            Return writer.ToString()
        End Using
    End Function


    Private Shared Function Deserialize(xml As String) As PlayerActionFile
        Dim serializer As New XmlSerializer(GetType(PlayerActionFile))

        Using reader As New StringReader(xml)
            Return CType(serializer.Deserialize(reader), PlayerActionFile)
        End Using
    End Function


    ''' <summary>
    ''' The XML of a file action as an older player saved it, with <paramref name="extra"/> after the timestamp.
    ''' </summary>
    Private Shared Function CreateOldXml(extra As String) As String
        Return "<?xml version=""1.0"" encoding=""utf-16""?>
<PlayerActionFile xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns:xsd=""http://www.w3.org/2001/XMLSchema"">
  <Name>Old</Name>
  <HasDuration>true</HasDuration>
  <Duration>1000</Duration>
  <FileToPlay>a.wav</FileToPlay>
  <FileTimestamp>2024-02-11T13:14:42</FileTimestamp>
" & extra & "</PlayerActionFile>"
    End Function


    ''' <summary>
    ''' A file with a saved peak and one without, both with current timestamps and durations.
    ''' </summary>
    Private Shared Function CreatePlaylistXml() As String
        Return "<?xml version=""1.0""?>
<PlayerActionCollection xmlns:xsd=""http://www.w3.org/2001/XMLSchema"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"" xmlns=""http://nextplayer.nikitins.dk"">
  <Items>
    <PlayerAction xsi:type=""PlayerActionFile"">
      <Name>Measured</Name>
      <HasDuration>true</HasDuration>
      <Duration>1000</Duration>
      <FileToPlay>Sounds/a.wav</FileToPlay>
      <FileTimestamp>2024-02-11T13:14:42</FileTimestamp>
      <TruePeak>1.1561</TruePeak>
    </PlayerAction>
    <PlayerAction xsi:type=""PlayerActionFile"">
      <Name>Old</Name>
      <HasDuration>true</HasDuration>
      <Duration>1000</Duration>
      <FileToPlay>Sounds/b.wav</FileToPlay>
      <FileTimestamp>2024-02-11T13:14:42</FileTimestamp>
    </PlayerAction>
  </Items>
</PlayerActionCollection>"
    End Function

#End Region

End Class

Imports System.ComponentModel
Imports System.IO
Imports System.Text.RegularExpressions
Imports System.Xml.Serialization
Imports Common
Imports PlayerActions


<TestClass>
<TestCategory("Stop position")>
Public Class StopKindTest

#Region " Fields "

    Private mLog As TestMessageLog

#End Region


#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        mLog = New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(mLog)
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow(StopPositionKinds.FromEnd, 3, StopPositionKinds.FromStart, 57)>
    <DataRow(StopPositionKinds.FromEnd, 3, StopPositionKinds.Length, 52)>
    <DataRow(StopPositionKinds.FromStart, 57, StopPositionKinds.Length, 52)>
    <DataRow(StopPositionKinds.FromStart, 57, StopPositionKinds.FromEnd, 3)>
    <DataRow(StopPositionKinds.Length, 52, StopPositionKinds.FromEnd, 3)>
    <DataRow(StopPositionKinds.Length, 52, StopPositionKinds.FromStart, 57)>
    Public Sub StopKind_Changed_PointKeptValueConverted(fromKind As StopPositionKinds, fromSec As Integer, toKind As StopPositionKinds, toSec As Integer)
        Dim file = CreateFile(fromKind, fromSec)

        file.StopKind = toKind

        Assert.AreEqual(toKind, file.StopKind)
        Assert.AreEqual(Sec(toSec), file.StopValue)
        Assert.AreEqual(Sec(3), file.StopPosition)
        Assert.IsTrue(file.HasStop)
    End Sub


    <TestMethod>
    Public Sub SelectNextStopKind_Called_CyclesThroughKinds()
        Dim file = CreateFile(StopPositionKinds.FromStart, 57)

        file.SelectNextStopKind()

        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)
        Assert.AreEqual(Sec(52), file.StopValue)

        file.SelectNextStopKind()

        Assert.AreEqual(StopPositionKinds.FromEnd, file.StopKind)
        Assert.AreEqual(Sec(3), file.StopValue)

        file.SelectNextStopKind()

        Assert.AreEqual(StopPositionKinds.FromStart, file.StopKind)
        Assert.AreEqual(Sec(57), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub StopKind_ChangedWithoutStop_NoStop()
        Dim file = CreateFile()

        file.StopKind = StopPositionKinds.FromStart

        Assert.AreEqual(StopPositionKinds.FromStart, file.StopKind)
        Assert.IsFalse(file.HasStop)
        Assert.AreEqual(TimeSpan.Zero, file.StopValue)
        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StopKind_ChangedPastEnd_PointAtEnd()
        Dim file = CreateFile(StopPositionKinds.FromStart, 70)

        file.StopKind = StopPositionKinds.Length

        Assert.AreEqual(Sec(55), file.StopValue)
        Assert.IsTrue(file.HasStop)
        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedWithLength_StopFollows()
        Dim file = CreateFile(StopPositionKinds.Length, 20)

        file.StartPosition = Sec(10)

        Assert.AreEqual(Sec(30), file.StopPosition)
        Assert.AreEqual(Sec(20), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedWithFromStart_StopStays()
        Dim file = CreateFile(StopPositionKinds.FromStart, 57)

        file.StartPosition = Sec(10)

        Assert.AreEqual(Sec(3), file.StopPosition)
        Assert.AreEqual(Sec(57), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedWithFromEnd_StopStays()
        Dim file = CreateFile(StopPositionKinds.FromEnd, 3)

        file.StartPosition = Sec(10)

        Assert.AreEqual(Sec(3), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedWithLengthPastEnd_PointClampedLengthKept()
        Dim file = CreateFile(StopPositionKinds.Length, 52)

        file.StartPosition = Sec(10)

        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)
        Assert.AreEqual(Sec(52), file.StopValue)
        Assert.IsTrue(file.HasStop)

        file.StartPosition = Sec(5)

        Assert.AreEqual(Sec(3), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedWithLength_StopNotified()
        Dim file = CreateFile(StopPositionKinds.Length, 20)
        Dim names = Watch(file)

        file.StartPosition = Sec(10)

        CollectionAssert.IsSubsetOf(
            {"StopPosition", "StopPositionReadOnly", "StopPositionMilliseconds", "IsPlayFromPositionUsable"},
            names)
        CollectionAssert.DoesNotContain(names, "StopValue")
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromEnd, 3, 3)>
    <DataRow(StopPositionKinds.FromStart, 57, 13)>
    <DataRow(StopPositionKinds.Length, 52, 13)>
    Public Sub Duration_Longer_StopKeptInItsKind(kind As StopPositionKinds, valueSec As Integer, cutSec As Integer)
        Dim file = CreateFile(kind, valueSec)

        file.Duration = Sec(70)

        Assert.AreEqual(Sec(cutSec), file.StopPosition)
        Assert.AreEqual(Sec(valueSec), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub Duration_ChangedWithFromStart_StopNotified()
        Dim file = CreateFile(StopPositionKinds.FromStart, 57)
        Dim names = Watch(file)

        file.Duration = Sec(70)

        CollectionAssert.IsSubsetOf({"StopPosition", "StopPositionReadOnly"}, names)
    End Sub


    <TestMethod>
    Public Sub Deserialize_OldFileWithStop_FromEnd()
        Dim file = Deserialize(OldXml(36775, 19311))

        Assert.AreEqual(StopPositionKinds.FromEnd, file.StopKind)
        Assert.IsTrue(file.HasStop)
        Assert.AreEqual(TimeSpan.FromMilliseconds(19311), file.StopValue)
        Assert.AreEqual(TimeSpan.FromMilliseconds(19311), file.StopPosition)
        Assert.AreEqual(TimeSpan.FromMilliseconds(36775), file.StartPosition)
    End Sub


    <TestMethod>
    Public Sub Deserialize_OldFileWithoutStop_NewStopIsLength()
        Dim file = Deserialize(OldXml(0, 0))

        Assert.IsFalse(file.HasStop)
        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)

        file.StopValue = Sec(10)

        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)
        Assert.AreEqual(TimeSpan.FromMilliseconds(172126), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub Serialize_OldFileWithStop_ByteIdentical()
        Assert.AreEqual(OldXml(36775, 19311), Serialize(Deserialize(OldXml(36775, 19311))))
    End Sub


    <TestMethod>
    Public Sub Serialize_OldFileWithoutStop_ByteIdentical()
        Assert.AreEqual(OldXml(0, 0), Serialize(Deserialize(OldXml(0, 0))))
    End Sub


    <TestMethod>
    Public Sub New_WithFileName_LengthWithoutStop()
        Dim file As New PlayerActionFile("storm.wav")

        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)
        Assert.IsFalse(file.HasStop)
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromStart, 57, "<StopFromStart>57000</StopFromStart>")>
    <DataRow(StopPositionKinds.Length, 52, "<StopLength>52000</StopLength>")>
    Public Sub Serialize_KindCountedFromStart_RoundTrip(kind As StopPositionKinds, valueSec As Integer, element As String)
        Dim xml = Serialize(CreateFile(kind, valueSec))

        StringAssert.Contains(xml, element)
        StringAssert.Contains(xml, "<StopPosition>3000</StopPosition>")
        Assert.IsTrue(xml.IndexOf("<StopPosition>") < xml.IndexOf(element), xml)

        Dim loaded = Deserialize(xml)

        Assert.AreEqual(kind, loaded.StopKind)
        Assert.AreEqual(Sec(valueSec), loaded.StopValue)
        Assert.AreEqual(Sec(3), loaded.StopPosition)
        Assert.AreEqual(xml, Serialize(loaded))
    End Sub


    <TestMethod>
    Public Sub Serialize_FromEndChosen_NoNewElement()
        Dim xml = Serialize(CreateFile(StopPositionKinds.FromEnd, 3))

        StringAssert.Contains(xml, "<StopPosition>3000</StopPosition>")
        Assert.IsFalse(xml.Contains("StopFromStart"), xml)
        Assert.IsFalse(xml.Contains("StopLength"), xml)
    End Sub


    <TestMethod>
    Public Sub Serialize_NoStop_NoNewElement()
        Dim xml = Serialize(New PlayerActionFile("storm.wav"))

        StringAssert.Contains(xml, "<StopPosition>0</StopPosition>")
        Assert.IsFalse(xml.Contains("StopFromStart"), xml)
        Assert.IsFalse(xml.Contains("StopLength"), xml)
    End Sub


    <TestMethod>
    Public Sub Deserialize_KindElementBeforeStopPosition_KindKept()
        Dim xml = Serialize(CreateFile(StopPositionKinds.Length, 52))
        xml = xml.Replace(vbCrLf & "  <StopLength>52000</StopLength>", String.Empty)
        xml = xml.Replace("<StopPosition>", "<StopLength>52000</StopLength>" & vbCrLf & "  <StopPosition>")

        Dim loaded = Deserialize(xml)

        Assert.AreEqual(StopPositionKinds.Length, loaded.StopKind)
        Assert.AreEqual(Sec(52), loaded.StopValue)
        Assert.AreEqual(Sec(3), loaded.StopPosition)
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromStart, 57)>
    <DataRow(StopPositionKinds.Length, 52)>
    Public Sub Deserialize_KindElementIgnored_SameStopFromEnd(kind As StopPositionKinds, valueSec As Integer)
        Dim loaded = Deserialize(RemoveKindElement(Serialize(CreateFile(kind, valueSec))))

        Assert.AreEqual(StopPositionKinds.FromEnd, loaded.StopKind)
        Assert.AreEqual(Sec(3), loaded.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StopValue_Zero_StopRemoved()
        Dim file = CreateFile(StopPositionKinds.Length, 20)

        file.StopValue = TimeSpan.Zero

        Assert.IsFalse(file.HasStop)
        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)
        Assert.AreEqual(TimeSpan.Zero, file.StopValue)
        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)
    End Sub


    <TestMethod>
    Public Sub StopValue_FromStartBeforeStart_EndsAtStart()
        Dim file = CreateFile(StopPositionKinds.FromStart, 3)

        Assert.AreEqual(Sec(57), file.StopPosition)

        file.PlayFromPosition = Sec(10)

        Assert.IsFalse(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub StopValue_FromStartBeyondEnd_PlaysToEnd()
        Dim file = CreateFile(StopPositionKinds.FromStart, 70)

        Assert.IsTrue(file.HasStop)
        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)
        Assert.AreEqual(Sec(70), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub StopValue_NoDuration_KeptAndResolvedLater()
        Dim file = CreateFileWithoutDuration()

        file.StopKind = StopPositionKinds.Length
        file.StopValue = Sec(10)

        Assert.IsTrue(file.HasStop)
        Assert.AreEqual(Sec(10), file.StopValue)
        Assert.AreEqual(TimeSpan.Zero, file.StopPosition)

        file.HasDuration = True
        file.Duration = Sec(60)

        Assert.AreEqual(Sec(45), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub Serialize_NoDuration_LengthKept()
        Dim file = CreateFileWithoutDuration()
        file.StopKind = StopPositionKinds.Length
        file.StopValue = Sec(10)

        Dim xml = Serialize(file)

        StringAssert.Contains(xml, "<StopLength>10000</StopLength>")
        StringAssert.Contains(xml, "<StopPosition>0</StopPosition>")

        Dim loaded = Deserialize(xml)

        Assert.AreEqual(StopPositionKinds.Length, loaded.StopKind)
        Assert.AreEqual(Sec(10), loaded.StopValue)
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromEnd, 10)>
    <DataRow(StopPositionKinds.FromStart, 50)>
    <DataRow(StopPositionKinds.Length, 45)>
    Public Sub StopPosition_SetWithKind_ValueInKind(kind As StopPositionKinds, valueSec As Integer)
        Dim file = CreateFile(kind)

        file.StopPosition = Sec(10)

        Assert.AreEqual(kind, file.StopKind)
        Assert.AreEqual(Sec(valueSec), file.StopValue)
        Assert.AreEqual(Sec(10), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StopPosition_SetZero_StopRemoved()
        Dim file = CreateFile(StopPositionKinds.Length, 20)

        file.StopPosition = TimeSpan.Zero

        Assert.IsFalse(file.HasStop)
    End Sub


    <TestMethod>
    Public Sub StopPosition_SetOnOldFileWithoutStop_Length()
        Dim file = Deserialize(OldXml(0, 0))

        file.StopPosition = Sec(10)

        Assert.AreEqual(StopPositionKinds.Length, file.StopKind)
        Assert.AreEqual(TimeSpan.FromMilliseconds(172126), file.StopValue)
    End Sub


    <TestMethod>
    Public Sub StopPosition_SetBeforeStartWithLength_StopAtStart()
        Dim file = CreateFile(StopPositionKinds.Length)

        file.StopPosition = Sec(58)

        Assert.IsTrue(file.HasStop)
        Assert.AreEqual(TimeSpan.Zero, file.StopValue)
        Assert.AreEqual(Sec(55), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StopPosition_SetWithoutDuration_KeptFromEnd()
        Dim file = CreateFileWithoutDuration()
        file.StopKind = StopPositionKinds.Length

        file.StopPosition = Sec(3)

        Assert.AreEqual(StopPositionKinds.FromEnd, file.StopKind)
        Assert.AreEqual(Sec(3), file.StopPosition)
    End Sub


    <TestMethod>
    Public Sub StopKind_Changed_SaveNeeded()
        Dim file = CreateFile(StopPositionKinds.FromStart, 57)
        file.IsSaveNeeded = False

        file.StopKind = StopPositionKinds.Length

        Assert.IsTrue(file.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub StopPosition_SameValueWritten_NothingChanged()
        Dim file = Deserialize(OldXml(36775, 19311))
        file.IsSaveNeeded = False
        Dim names = Watch(file)

        file.StopPosition = TimeSpan.FromMilliseconds(19311)

        Assert.IsFalse(file.IsSaveNeeded)
        Assert.AreEqual(0, names.Count)
    End Sub

#End Region


#Region " Utility "

    Private Shared Function Sec(seconds As Double) As TimeSpan
        Return TimeSpan.FromSeconds(seconds)
    End Function


    ''' <summary>
    ''' A loaded file of 60 s that starts at 5 s, with a stop of the given kind and value [s] when a value is given.
    ''' </summary>
    Private Shared Function CreateFile(Optional kind As StopPositionKinds? = Nothing, Optional valueSec As Double = 0) As PlayerActionFile
        Dim file As New PlayerActionFile() With {
            .Name = "Storm",
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(60),
            .StartPosition = TimeSpan.FromSeconds(5)
        }

        If kind.HasValue Then
            file.StopKind = kind.Value
        End If

        If valueSec > 0 Then
            file.StopValue = TimeSpan.FromSeconds(valueSec)
        End If

        Return file
    End Function


    Private Shared Function CreateFileWithoutDuration() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Storm",
            .StartPosition = TimeSpan.FromSeconds(5)
        }
    End Function


    Private Shared Function Watch(file As PlayerActionFile) As List(Of String)
        Dim names As New List(Of String)()
        AddHandler file.PropertyChanged, Sub(sender As Object, args As PropertyChangedEventArgs) names.Add(args.PropertyName)
        Return names
    End Function


    ''' <summary>
    ''' The XML of a file action as an older player wrote it, with the given start and stop positions [ms].
    ''' </summary>
    Private Shared Function OldXml(startMs As Integer, stopMs As Integer) As String
        Return String.Join(vbCrLf, {
            "<?xml version=""1.0"" encoding=""utf-16""?>",
            "<PlayerActionFile xmlns:xsd=""http://www.w3.org/2001/XMLSchema"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">",
            "  <IsEnabled>true</IsEnabled>",
            "  <Name>Undiscovered creature</Name>",
            "  <ExecutionType>MainCrossFade</ExecutionType>",
            "  <DelayType>TimedBeforeEnd</DelayType>",
            "  <DelayReference>LastProducer</DelayReference>",
            "  <DelayBefore>15000</DelayBefore>",
            "  <HasDuration>true</HasDuration>",
            "  <Duration>182126</Duration>",
            "  <FileToPlay>../Source files/danosongs.com-undiscovered-creature-instr.mp3</FileToPlay>",
            "  <FileTimestamp>2024-02-11T13:14:43</FileTimestamp>",
            "  <IsMuted>false</IsMuted>",
            "  <Volume>1</Volume>",
            "  <SoundPositionMode>Panning</SoundPositionMode>",
            "  <Balance>-0.01</Balance>",
            "  <X>0</X>",
            "  <Y>0</Y>",
            "  <Z>0</Z>",
            $"  <StartPosition>{startMs}</StartPosition>",
            $"  <StopPosition>{stopMs}</StopPosition>",
            "</PlayerActionFile>"
        })
    End Function


    ''' <summary>
    ''' The XML without the element of the stop kind, as an older player reads it.
    ''' </summary>
    Private Shared Function RemoveKindElement(xml As String) As String
        Return Regex.Replace(xml, "\r\n\s*<Stop(FromStart|Length)>[^<]*</Stop(FromStart|Length)>", String.Empty)
    End Function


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

#End Region

End Class

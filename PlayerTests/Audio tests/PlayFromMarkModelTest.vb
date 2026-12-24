Imports System.Collections.Specialized
Imports System.ComponentModel
Imports System.IO
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions


<TestClass>
<TestCategory("Play from mark")>
Public Class PlayFromMarkModelTest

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
    Public Sub PlayFromPosition_Set_ThreeNotifications()
        Dim file = CreateFile()
        Dim names = Watch(file)

        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        CollectionAssert.IsSubsetOf(
            {"PlayFromPosition", "HasPlayFromPosition", "IsPlayFromPositionUsable"},
            names)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_Set_MarkUsable()
        Dim file = CreateFile()

        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        Assert.IsTrue(file.HasPlayFromPosition)
        Assert.IsTrue(file.IsPlayFromPositionUsable)
        Assert.AreEqual(Of TimeSpan?)(TimeSpan.FromSeconds(10), file.UsablePlayFromPosition)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_Removed_NoMark()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        file.PlayFromPosition = Nothing

        Assert.IsFalse(file.HasPlayFromPosition)
        Assert.IsFalse(file.IsPlayFromPositionUsable)
        Assert.IsFalse(file.UsablePlayFromPosition.HasValue)
    End Sub


    <TestMethod>
    <DataRow(2, 5, 0)>
    <DataRow(58, 0, 5)>
    <DataRow(61, 0, 0)>
    Public Sub PlayFromPosition_OutsidePlayedPart_NotUsable(markSec As Integer, startSec As Integer, stopSec As Integer)
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.FromSeconds(startSec)
        file.StopPosition = TimeSpan.FromSeconds(stopSec)

        file.PlayFromPosition = TimeSpan.FromSeconds(markSec)

        Assert.IsFalse(file.IsPlayFromPositionUsable)
        Assert.IsFalse(file.UsablePlayFromPosition.HasValue)
        Assert.IsTrue(file.HasPlayFromPosition)
    End Sub


    <TestMethod>
    <DataRow(5, 5, 0)>
    <DataRow(55, 0, 5)>
    Public Sub PlayFromPosition_AtPlayedPartBoundary_Usable(markSec As Integer, startSec As Integer, stopSec As Integer)
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.FromSeconds(startSec)
        file.StopPosition = TimeSpan.FromSeconds(stopSec)

        file.PlayFromPosition = TimeSpan.FromSeconds(markSec)

        Assert.IsTrue(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub StartPosition_MovedPastMark_UsableNotified()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.FromSeconds(10)
        Dim names = Watch(file)

        file.StartPosition = TimeSpan.FromSeconds(20)

        CollectionAssert.Contains(names, "IsPlayFromPositionUsable")
        Assert.IsFalse(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub StopPosition_MovedPastMark_UsableNotified()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.FromSeconds(50)
        Dim names = Watch(file)

        file.StopPosition = TimeSpan.FromSeconds(20)

        CollectionAssert.Contains(names, "IsPlayFromPositionUsable")
        Assert.IsFalse(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub Duration_Shortened_UsableNotified()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.FromSeconds(50)
        Dim names = Watch(file)

        file.Duration = TimeSpan.FromSeconds(40)

        CollectionAssert.Contains(names, "IsPlayFromPositionUsable")
        Assert.IsFalse(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_Set_PlaylistNotModified()
        Dim file = CreateFile()
        Dim list As New PlayerActionCollection()
        list.Items.Add(file)

        Using strm As New MemoryStream()
            list.Save(strm, Path.Combine(Path.GetTempPath(), "play-from-mark.tpl"))
        End Using

        Assert.IsFalse(list.IsSaveNeeded)
        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        Assert.IsFalse(file.IsSaveNeeded)
        Assert.IsFalse(list.IsSaveNeeded)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_Set_NotSerialized()
        Dim file = CreateFile()
        file.FileToPlay = "storm.wav"
        file.PlayFromPosition = TimeSpan.FromSeconds(10)
        Dim list As New PlayerActionCollection()
        list.Items.Add(file)

        Using strm As New MemoryStream()
            list.Save(strm)
            Dim xml = Text.Encoding.UTF8.GetString(strm.ToArray())

            StringAssert.Contains(xml, "storm.wav")
            Assert.IsFalse(xml.Contains("PlayFrom"), xml)
        End Using
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_SetOnTriggeredFile_NoMessage()
        Dim file = CreateFile()
        file.DelayType = DelayTypes.TimedAfterEnd

        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        Assert.AreEqual(0, mLog.Commands.Count)
    End Sub


    <TestMethod>
    Public Sub Stop_MarkedFile_PositionAtStartPosition()
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.FromSeconds(3)
        file.PlayFromPosition = TimeSpan.FromSeconds(10)
        file.PlayPosition = TimeSpan.FromSeconds(20)

        file.Stop(False)

        Assert.AreEqual(TimeSpan.FromSeconds(3), file.PlayPosition)
    End Sub


    <TestMethod>
    Public Sub CanSetPlayFromPosition_LoadedFile_True()
        Assert.IsTrue(CreateFile().CanSetPlayFromPosition)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_LoadingFailed_NotUsable()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.Zero

        file.IsLoadingFailed = True

        Assert.IsFalse(file.CanSetPlayFromPosition)
        Assert.IsFalse(file.IsPlayFromPositionUsable)
        Assert.IsFalse(file.UsablePlayFromPosition.HasValue)
        Assert.IsTrue(file.HasPlayFromPosition)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_NoDuration_NotUsable()
        Dim file = CreateFile()
        file.HasDuration = False

        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        Assert.IsFalse(file.CanSetPlayFromPosition)
        Assert.IsFalse(file.IsPlayFromPositionUsable)
        Assert.IsFalse(file.UsablePlayFromPosition.HasValue)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_ZeroDurationMarkAtZero_NotUsable()
        Dim file = CreateFile()
        file.Duration = TimeSpan.Zero

        file.PlayFromPosition = TimeSpan.Zero

        Assert.IsFalse(file.CanSetPlayFromPosition)
        Assert.IsFalse(file.IsPlayFromPositionUsable)
    End Sub


    <TestMethod>
    Public Sub IsLoadingFailed_Set_CanSetAndUsableNotified()
        Dim file = CreateFile()
        file.PlayFromPosition = TimeSpan.FromSeconds(10)
        Dim names = Watch(file)

        file.IsLoadingFailed = True

        CollectionAssert.IsSubsetOf({"CanSetPlayFromPosition", "IsPlayFromPositionUsable"}, names)
    End Sub


    <TestMethod>
    Public Sub HasDuration_Cleared_CanSetNotified()
        Dim file = CreateFile()
        Dim names = Watch(file)

        file.HasDuration = False

        CollectionAssert.Contains(names, "CanSetPlayFromPosition")
        Assert.IsFalse(file.CanSetPlayFromPosition)
    End Sub


    <TestMethod>
    Public Sub PlayFromPosition_Set_ListSeesHasPlayFromPosition()
        Dim file = CreateFile()
        Dim list As New PlayerActionCollection()
        list.Items.Add(file)
        Dim names As New List(Of String)()
        AddHandler list.CollectionChanged,
            Sub(sender As Object, args As NotifyCollectionChangedEventArgs)
                names.Add(CType(args, PlayerNotifyCollectionChangedEventArgs).ChangedProperty?.Name)
            End Sub

        file.PlayFromPosition = TimeSpan.FromSeconds(10)

        CollectionAssert.Contains(names, "HasPlayFromPosition")
    End Sub


    <TestMethod>
    Public Sub Effect_PrepareStartAt_StartsAlongItsCurve()
        Dim effect = CreateRamp(CreatePlayingTarget(20))

        effect.PrepareStartAt(TimeSpan.FromSeconds(5))
        effect.Start()

        Assert.AreEqual(TimeSpan.FromSeconds(5), effect.PlayPosition)
        Assert.AreEqual(0.5, effect.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub Effect_StartedAlongItsCurve_FollowsItsTarget()
        Dim target = CreatePlayingTarget(20)
        Dim effect = CreateRamp(target)
        effect.PrepareStartAt(TimeSpan.FromSeconds(5))
        effect.Start()

        target.Progress(TimeSpan.FromSeconds(21))
        effect.UpdatePlayPosition()

        Assert.AreEqual(TimeSpan.FromSeconds(6), effect.PlayPosition)
        Assert.AreEqual(0.6, effect.EffectiveVolume, 0.001)
    End Sub


    <TestMethod>
    Public Sub Effect_StartAfterStartAlongItsCurve_StartsAtBeginning()
        Dim effect = CreateRamp(CreatePlayingTarget(20))
        effect.PrepareStartAt(TimeSpan.FromSeconds(5))
        effect.Start()
        effect.Stop(False)

        effect.PrepareStart()
        effect.Start()

        Assert.AreEqual(TimeSpan.Zero, effect.PlayPosition)
        Assert.AreEqual(0, effect.EffectiveVolume, 0.001)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' A playing producer at the given play position [s].
    ''' </summary>
    Private Shared Function CreatePlayingTarget(positionSec As Double) As TestPlayerProducer
        Dim target As New TestPlayerProducer() With {
            .Name = "Rain",
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(60)
        }

        target.PrepareStartAt(TimeSpan.FromSeconds(positionSec))
        Return target
    End Function


    ''' <summary>
    ''' A volume effect on the target that rises from 0 to 1 in 10 s and holds.
    ''' </summary>
    Private Shared Function CreateRamp(target As ISoundProducer) As PlayerActionEffect
        Dim effect As New PlayerActionEffect() With {.Name = "Swell"}
        effect.AutomationPointList.Add(New AutomationPoint(0, 0))
        effect.AutomationPointList.Add(New AutomationPoint(10000, 1))
        effect.TargetList.Add(target)

        Return effect
    End Function


    Private Shared Function CreateFile() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Storm",
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(60)
        }
    End Function


    Private Shared Function Watch(file As PlayerActionFile) As List(Of String)
        Dim names As New List(Of String)()
        AddHandler file.PropertyChanged, Sub(sender As Object, args As PropertyChangedEventArgs) names.Add(args.PropertyName)
        Return names
    End Function

#End Region

End Class

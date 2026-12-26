Imports Common
Imports NextPlayer
Imports PlayerActions


<TestClass>
<TestCategory("Play from mark")>
Public Class PlayFromMarkRulesTest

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
    Public Sub SetAtPlayPosition_Paused_MarkSet()
        Dim file = CreateFile()
        file.PlayPosition = TimeSpan.FromSeconds(20)

        Dim result = PlayFromMarkRules.SetAtPlayPosition(file, mLog)

        Assert.IsTrue(result)
        Assert.AreEqual(Of TimeSpan?)(TimeSpan.FromSeconds(20), file.PlayFromPosition)
        CollectionAssert.AreEqual({"MarkSet 00:00:20"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub SetAtPlayPosition_NoPosition_NotSetAndTold()
        Dim file = CreateFile()

        Dim result = PlayFromMarkRules.SetAtPlayPosition(file, mLog)

        Assert.IsFalse(result)
        Assert.IsFalse(file.HasPlayFromPosition)
        CollectionAssert.AreEqual({"MarkNotSetNoPosition"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub SetAtPlayPosition_NotLoaded_NotSetAndTold()
        Dim file = CreateFile()
        file.PlayPosition = TimeSpan.FromSeconds(20)
        file.IsLoadingFailed = True

        Dim result = PlayFromMarkRules.SetAtPlayPosition(file, mLog)

        Assert.IsFalse(result)
        Assert.IsFalse(file.HasPlayFromPosition)
        CollectionAssert.AreEqual({"MarkNotSetNotLoaded"}, mLog.Commands)
    End Sub


    <TestMethod>
    Public Sub SetAtPlayPosition_AfterStop_NotSetAndTold()
        Dim file = CreateFile()
        file.StopPosition = TimeSpan.FromSeconds(10)
        file.PlayPosition = TimeSpan.FromSeconds(55)

        Dim result = PlayFromMarkRules.SetAtPlayPosition(file, mLog)

        Assert.IsFalse(result)
        Assert.IsFalse(file.HasPlayFromPosition)
        CollectionAssert.AreEqual({"MarkNotSetNoPosition"}, mLog.Commands)
    End Sub


    <TestMethod>
    <DataRow(False, False, 20, False)>
    <DataRow(True, False, 0, True)>
    <DataRow(True, False, 20, True)>
    <DataRow(True, True, 0, False)>
    <DataRow(True, True, 20, True)>
    Public Sub CanExecuteSet_Cases_Ok(hasItem As Boolean, withParameter As Boolean, playPositionSec As Integer, expected As Boolean)
        Dim file = CreateFile()
        file.PlayPosition = TimeSpan.FromSeconds(playPositionSec)
        Dim item = If(hasItem, file, Nothing)
        Dim parameter = If(withParameter, CObj(file), Nothing)

        Assert.AreEqual(expected, PlayFromMarkRules.CanExecuteSet(item, parameter))
    End Sub


    <TestMethod>
    Public Sub CanSetAtPlayPosition_AtStart_False()
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.FromSeconds(5)
        file.PlayPosition = TimeSpan.FromSeconds(5)

        Assert.IsFalse(PlayFromMarkRules.CanSetAtPlayPosition(file))
    End Sub


    <TestMethod>
    Public Sub CanSetAtPlayPosition_InsidePlayedPart_True()
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.FromSeconds(5)
        file.PlayPosition = TimeSpan.FromSeconds(6)

        Assert.IsTrue(PlayFromMarkRules.CanSetAtPlayPosition(file))
    End Sub

#End Region


#Region " Utility "

    Private Shared Function CreateFile() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Storm",
            .HasDuration = True,
            .Duration = TimeSpan.FromSeconds(60)
        }
    End Function

#End Region

End Class

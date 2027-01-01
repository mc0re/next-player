Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Reports
Imports WpfResources


''' <summary>
''' The names and texts the reports show for the actions.
''' </summary>
<TestClass>
<TestCategory("Reports")>
Public Class ReportPlayerActionTest

#Region " Init and clean-up "

    <TestInitialize>
    Public Sub Initialize()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(New TestEffectDurationConfiguration())
        InterfaceMapper.SetInstance(Of IMessageLog)(New TestMessageLog())
    End Sub

#End Region


#Region " Tests "

    <TestMethod>
    <DataRow(EffectOperationTypes.Assign, "Set")>
    <DataRow(EffectOperationTypes.Multiply, "Apply to original")>
    <DataRow(EffectOperationTypes.ChainMultiply, "Apply on top")>
    <DataRow(EffectOperationTypes.Bypass, "Bypass")>
    Public Sub ReportPlayerAction_VolumeEffect_OperationName(op As EffectOperationTypes, expected As String)
        Dim action As New PlayerActionEffect() With {.OperationType = op}

        Assert.AreEqual(expected, ReportPlayerAction.GetOperationName(action))
    End Sub


    <TestMethod>
    <DataRow(EffectOperationTypes.Assign, "Set")>
    <DataRow(EffectOperationTypes.Multiply, "Apply to original")>
    <DataRow(EffectOperationTypes.ChainMultiply, "Apply on top")>
    <DataRow(EffectOperationTypes.Bypass, "Bypass")>
    Public Sub ReportPlayerAction_PanningEffect_OperationName(op As EffectOperationTypes, expected As String)
        Dim action As New PlayerActionPanningAutomation() With {.OperationType = op}

        Assert.AreEqual(expected, ReportPlayerAction.GetOperationName(action))
    End Sub


    <TestMethod>
    <DataRow(PositionAutomationModes.Balance, "2D")>
    <DataRow(PositionAutomationModes.Coordinates, "3D")>
    Public Sub ReportPlayerAction_PanningMode_Name(mode As PositionAutomationModes, expected As String)
        Dim action As New PlayerActionPanningAutomation() With {.PositionMode = mode}

        Assert.AreEqual(expected, ReportPlayerAction.GetPositionModeName(action))
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_Comment_NoNames()
        Dim action As New PlayerActionComment()

        Assert.IsNull(ReportPlayerAction.GetOperationName(action))
        Assert.IsNull(ReportPlayerAction.GetPositionModeName(action))
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_PanningEffect_Mapped()
        Dim report As New ReportPlayerAction(New PlayerActionPanningAutomation() With {
            .OperationType = EffectOperationTypes.ChainMultiply,
            .PositionMode = PositionAutomationModes.Coordinates
        })

        Assert.AreEqual("Apply on top", report.OperationType)
        Assert.AreEqual("3D", report.PositionMode)
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromStart, "Stop at 02:42.815")>
    <DataRow(StopPositionKinds.Length, "Play for 02:06.308")>
    <DataRow(StopPositionKinds.FromEnd, "Cut end 00:19.311")>
    Public Sub ReportPlayerAction_StopKind_StopText(kind As StopPositionKinds, expected As String)
        Dim file = CreateFile()
        file.StopKind = StopPositionKinds.FromStart
        file.StopValue = TimeSpan.FromMilliseconds(162815)
        file.StopKind = kind

        Dim report As New ReportPlayerAction(file)

        Assert.AreEqual(expected, report.StopText)
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_NoStop_EmptyStopText()
        Dim report As New ReportPlayerAction(CreateFile())

        Assert.AreEqual(String.Empty, report.StopText)
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_OldFileStop_CutEnd()
        Dim file = CreateFile()
        file.StopPositionMilliseconds = 19311

        Dim report As New ReportPlayerAction(file)

        Assert.AreEqual("Cut end 00:19.311", report.StopText)
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_LengthWithHours_HoursShown()
        Dim file As New PlayerActionFile() With {
            .Name = "Long",
            .HasDuration = True,
            .Duration = TimeSpan.FromHours(2)
        }
        file.StopKind = StopPositionKinds.Length
        file.StopValue = TimeSpan.FromMinutes(70)

        Dim report As New ReportPlayerAction(file)

        Assert.AreEqual("Play for 01:10:00.000", report.StopText)
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_StartPosition_StartText()
        Dim withStart As New ReportPlayerAction(CreateFile())
        Dim file = CreateFile()
        file.StartPosition = TimeSpan.Zero
        Dim withoutStart As New ReportPlayerAction(file)

        Assert.AreEqual("Start at 00:36.507", withStart.StartText)
        Assert.AreEqual(String.Empty, withoutStart.StartText)
    End Sub


    <TestMethod>
    Public Sub ReportPlayerAction_Comment_NoPositionTexts()
        Dim report As New ReportPlayerAction(New PlayerActionComment())

        Assert.AreEqual(String.Empty, report.StartText)
        Assert.AreEqual(String.Empty, report.StopText)
    End Sub


    <TestMethod>
    <DataRow(0.0)>
    <DataRow(19311.0)>
    <DataRow(162815.0)>
    <DataRow(3599999.0)>
    <DataRow(3600000.0)>
    <DataRow(4200000.0)>
    <DataRow(36061001.0)>
    Public Sub ReportPlayerAction_FormatTime_AsEditor(ms As Double)
        Dim value = TimeSpan.FromMilliseconds(ms)

        Assert.AreEqual(TimeSpanFormatConverter.TimeSpanToString(value, "{0:mm\:ss\.fff}"), ReportPlayerAction.FormatTime(value))
    End Sub


    <TestMethod>
    <DataRow(StopPositionKinds.FromStart, "Stop at")>
    <DataRow(StopPositionKinds.Length, "Play for")>
    <DataRow(StopPositionKinds.FromEnd, "Cut end")>
    Public Sub StopKindNames_Kind_Name(kind As StopPositionKinds, expected As String)
        Assert.AreEqual(expected, StopKindNames.GetName(kind))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' A file of 03:02.126 that starts at 00:36.507.
    ''' </summary>
    Private Shared Function CreateFile() As PlayerActionFile
        Return New PlayerActionFile() With {
            .Name = "Storm",
            .HasDuration = True,
            .Duration = TimeSpan.FromMilliseconds(182126),
            .StartPosition = TimeSpan.FromMilliseconds(36507)
        }
    End Function

#End Region

End Class

Imports AudioPlayerLibrary
Imports PlayerActions
Imports Reports


''' <summary>
''' The names the reports show for the operation and the mode of an effect.
''' </summary>
<TestClass>
<TestCategory("Reports")>
Public Class ReportPlayerActionTest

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

#End Region

End Class

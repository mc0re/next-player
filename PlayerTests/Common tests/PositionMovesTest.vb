Imports Common
Imports NextPlayer
Imports PlayerActions
Imports WpfResources


<TestClass>
<TestCategory("Voice commands")>
Public Class PositionMovesTest

#Region " Tests "

    <TestMethod>
    <DataRow("CoordinateXDownCommand", "Position left", CoordinateAxes.X, -1)>
    <DataRow("CoordinateXUpCommand", "Position right", CoordinateAxes.X, 1)>
    <DataRow("CoordinateYDownCommand", "Position forward", CoordinateAxes.Y, 1)>
    <DataRow("CoordinateYUpCommand", "Position back", CoordinateAxes.Y, -1)>
    <DataRow("CoordinateZDownCommand", "Position down", CoordinateAxes.Z, -1)>
    <DataRow("CoordinateZUpCommand", "Position up", CoordinateAxes.Z, 1)>
    Public Sub PositionMoves_Command_MovesAsEditorShows(cmdName As String, phrase As String, axis As CoordinateAxes, sign As Integer)
        Dim move = PositionMoves.GetMove(cmdName)

        Assert.AreEqual(phrase, CommandList.GetCommandDescription(cmdName).DefaultText)
        Assert.AreEqual(axis, move.Axis)
        Assert.AreEqual(sign, move.Sign)
    End Sub


    <TestMethod>
    Public Sub PositionMoves_Forward_RaisesY()
        Dim file As New PlayerActionFile()

        Dim y = PositionMoves.Apply(file, "CoordinateYDownCommand", 0.05F)

        Assert.AreEqual(0.05F, y, 0.0001F)
        Assert.AreEqual(0.05F, file.Y, 0.0001F)
        Assert.AreEqual(SoundPositionModes.Coordinates, file.SoundPositionMode)
        Assert.AreEqual(0F, file.X)
        Assert.AreEqual(0F, file.Z)
    End Sub


    <TestMethod>
    Public Sub PositionMoves_Back_LowersY()
        Dim file As New PlayerActionFile()

        PositionMoves.Apply(file, "CoordinateYUpCommand", 0.05F)

        Assert.AreEqual(-0.05F, file.Y, 0.0001F)
    End Sub

#End Region

End Class

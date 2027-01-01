Imports PlayerActions
Imports WpfResources


''' <summary>
''' The position commands (keys and voice) as moves along the room axes, as the position editor shows them: X left to
''' right, Y behind to in front, Z below to above.
''' </summary>
''' <remarks>
''' The command names are the keys of the routed commands and of the stored voice settings, so they stay:
''' "CoordinateYDownCommand" ("Position forward") moves to the front, +Y.
''' </remarks>
Public NotInheritable Class PositionMoves

#Region " Fields "

    Private Shared ReadOnly sMoves As New Dictionary(Of String, (Axis As CoordinateAxes, Sign As Integer)) From {
        {"CoordinateXDownCommand", (CoordinateAxes.X, -1)},
        {"CoordinateXUpCommand", (CoordinateAxes.X, 1)},
        {"CoordinateYDownCommand", (CoordinateAxes.Y, 1)},
        {"CoordinateYUpCommand", (CoordinateAxes.Y, -1)},
        {"CoordinateZDownCommand", (CoordinateAxes.Z, -1)},
        {"CoordinateZUpCommand", (CoordinateAxes.Z, 1)}
    }

#End Region


#Region " API "

    ''' <summary>
    ''' The axis and the direction (-1 or 1) of a position command, by its name.
    ''' </summary>
    Public Shared Function GetMove(commandName As String) As (Axis As CoordinateAxes, Sign As Integer)
        Return sMoves(commandName)
    End Function


    ''' <summary>
    ''' Move the file one step by the command, in room coordinates.
    ''' </summary>
    ''' <returns>The new value of the moved coordinate.</returns>
    Public Shared Function Apply(item As PlayerActionFile, commandName As String, stepSize As Single) As Single
        Dim move = GetMove(commandName)
        Dim delta = move.Sign * stepSize
        item.SoundPositionMode = SoundPositionModes.Coordinates

        Select Case move.Axis
            Case CoordinateAxes.X
                item.X += delta
                Return item.X

            Case CoordinateAxes.Y
                item.Y += delta
                Return item.Y

            Case Else
                item.Z += delta
                Return item.Z
        End Select
    End Function

#End Region

End Class

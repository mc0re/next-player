Imports System.Globalization


''' <summary>
''' Where a sound plays: its balance, or its coordinates in the room; -1..1 spans the full balance or the room.
''' </summary>
''' <remarks>
''' In <see cref="PositionAutomationModes.Balance"/> only <see cref="X"/> counts, as the balance. Panning effects
''' stacked as offsets may pass -1..1: the output limits a balance, a coordinate beyond is outside the room.
''' </remarks>
Public Structure SoundPosition

#Region " Properties "

    ''' <summary>
    ''' The balance (-1 left .. 1 right), or the X coordinate (-1 left wall .. 1 right wall).
    ''' </summary>
    Public ReadOnly Property X As Double


    ''' <summary>
    ''' The Y coordinate (-1 back wall .. 1 front wall).
    ''' </summary>
    Public ReadOnly Property Y As Double


    ''' <summary>
    ''' The Z coordinate (-1 floor .. 1 ceiling).
    ''' </summary>
    Public ReadOnly Property Z As Double

#End Region


#Region " Init and clean-up "

    Public Sub New(x As Double, Optional y As Double = 0, Optional z As Double = 0)
        Me.X = x
        Me.Y = y
        Me.Z = z
    End Sub

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return String.Format(CultureInfo.InvariantCulture, "{0}, {1}, {2}", X, Y, Z)
    End Function

#End Region

End Structure

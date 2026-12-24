Imports System.Runtime.InteropServices


''' <summary>
''' Keeps the computer and the display awake through <c>SetThreadExecutionState</c>.
''' </summary>
''' <remarks>
''' Hold and release on the same thread: the state belongs to the calling thread, and it ends with the process.
''' </remarks>
Public Class PowerRequest
    Implements IPowerRequest

#Region " Constants "

    Private Const EsContinuous As UInteger = &H80000000UI


    Private Const EsSystemRequired As UInteger = &H1UI


    Private Const EsDisplayRequired As UInteger = &H2UI

#End Region


#Region " IsHeld read-only property "

    Private mIsHeld As Boolean


    Public ReadOnly Property IsHeld As Boolean Implements IPowerRequest.IsHeld
        Get
            Return mIsHeld
        End Get
    End Property

#End Region


#Region " IPowerRequest implementation "

    Public Sub Hold() Implements IPowerRequest.Hold
        If mIsHeld Then Return

        mIsHeld = SetThreadExecutionState(EsContinuous Or EsSystemRequired Or EsDisplayRequired) <> 0
    End Sub


    Public Sub Release() Implements IPowerRequest.Release
        If Not mIsHeld Then Return

        SetThreadExecutionState(EsContinuous)
        mIsHeld = False
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Set the execution state of the calling thread; returns the previous state, 0 on failure.
    ''' </summary>
    <DllImport("kernel32.dll")>
    Private Shared Function SetThreadExecutionState(flags As UInteger) As UInteger
    End Function

#End Region

End Class

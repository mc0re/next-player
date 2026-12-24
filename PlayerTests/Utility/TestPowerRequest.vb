Imports Common


''' <summary>
''' A power request that counts the calls instead of asking Windows.
''' </summary>
Friend Class TestPowerRequest
    Implements IPowerRequest

#Region " Properties "

    ''' <summary>
    ''' Whether <see cref="Hold"/> fails as a refusal of Windows does.
    ''' </summary>
    Public Property IsRefusing As Boolean

    Public Property HoldCalls As Integer

    Public Property ReleaseCalls As Integer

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
        HoldCalls += 1

        If Not IsRefusing Then
            mIsHeld = True
        End If
    End Sub


    Public Sub Release() Implements IPowerRequest.Release
        ReleaseCalls += 1
        mIsHeld = False
    End Sub

#End Region

End Class

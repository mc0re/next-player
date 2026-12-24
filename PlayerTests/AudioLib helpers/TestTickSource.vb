Imports PlayerActions


''' <summary>
''' A tick source the test fires by hand.
''' </summary>
Friend Class TestTickSource
    Implements ITickSource

#Region " Tick event "

    Public Event Tick() Implements ITickSource.Tick

#End Region


#Region " Properties "

    Public ReadOnly Property Interval As Double Implements ITickSource.Interval

#End Region


#Region " IsRunning read-only property "

    Private mIsRunning As Boolean


    ''' <summary>
    ''' Whether the source is started.
    ''' </summary>
    Public ReadOnly Property IsRunning As Boolean
        Get
            Return mIsRunning
        End Get
    End Property

#End Region


#Region " IsDisposed read-only property "

    Private mIsDisposed As Boolean


    ''' <summary>
    ''' Whether the source is disposed.
    ''' </summary>
    Public ReadOnly Property IsDisposed As Boolean
        Get
            Return mIsDisposed
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(interval As Double)
        Me.Interval = interval
    End Sub


    Public Sub Dispose() Implements IDisposable.Dispose
        mIsDisposed = True
        mIsRunning = False
    End Sub

#End Region


#Region " ITickSource implementation "

    Public Sub Start() Implements ITickSource.Start
        If mIsDisposed Then Return

        mIsRunning = True
    End Sub


    Public Sub [Stop]() Implements ITickSource.Stop
        mIsRunning = False
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Raise <see cref="Tick"/>, whether started or not.
    ''' </summary>
    Public Sub Fire()
        RaiseEvent Tick()
    End Sub

#End Region

End Class
